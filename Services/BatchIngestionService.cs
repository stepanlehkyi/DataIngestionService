using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using DataIngestionService.Contracts;
using DataIngestionService.Data;
using Microsoft.EntityFrameworkCore;

namespace DataIngestionService.Services;

public interface IBatchIngestionService
{
    Task<BatchIngestResponse> IngestCsvAsync(Stream csvStream, CancellationToken cancellationToken);
}

public sealed class BatchIngestionService(
    AppDbContext db,
    IFingerprintService fingerprintService,
    TimeProvider timeProvider) : IBatchIngestionService
{
    private const int InsertChunkSize = 1500;

    public async Task<BatchIngestResponse> IngestCsvAsync(Stream csvStream, CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow();
        var rowResults = new List<BatchRowResult>();
        var pending = new List<PendingRow>();

        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            MissingFieldFound = null,
            BadDataFound = null,
            TrimOptions = TrimOptions.Trim,
            PrepareHeaderForMatch = args => args.Header.Trim().ToLowerInvariant()
        };

        using var reader = new StreamReader(csvStream, leaveOpen: true);
        using var csv = new CsvReader(reader, config);

        if (!await csv.ReadAsync())
            return new BatchIngestResponse { TotalRows = 0, RowResults = rowResults };

        csv.ReadHeader();
        var header = csv.HeaderRecord;
        if (header is null || header.Length == 0)
            return new BatchIngestResponse { TotalRows = 0, RowResults = rowResults };

        var required = new[] { "customerid", "transactiondate", "amount", "currency", "sourcechannel" };
        var headerSet = new HashSet<string>(header.Select(h => h.Trim().ToLowerInvariant()));
        foreach (var r in required)
        {
            if (!headerSet.Contains(r))
                throw new DomainValidationException(new[]
                {
                    $"CSV must contain column '{MapHeader(r)}'. Headers: {string.Join(", ", header)}"
                });
        }

        var rowNumber = 1;
        while (await csv.ReadAsync())
        {
            rowNumber++;
            cancellationToken.ThrowIfCancellationRequested();

            string customerId;
            string? dateRaw;
            string? amountRaw;
            string? currency;
            string sourceChannel;

            try
            {
                customerId = csv.GetField("customerid") ?? string.Empty;
                dateRaw = csv.GetField("transactiondate");
                amountRaw = csv.GetField("amount");
                currency = csv.GetField("currency");
                sourceChannel = csv.GetField("sourcechannel") ?? string.Empty;
            }
            catch
            {
                rowResults.Add(new BatchRowResult
                {
                    RowNumber = rowNumber,
                    Status = BatchRowStatus.Rejected,
                    Errors = new[] { "Failed to read required columns for this row." }
                });
                continue;
            }

            DateTimeOffset? occurred = null;
            if (!string.IsNullOrWhiteSpace(dateRaw))
            {
                if (DateTimeOffset.TryParse(dateRaw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dto1))
                    occurred = dto1;
                else if (DateTimeOffset.TryParse(dateRaw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var dto2))
                    occurred = dto2;
                else if (DateTimeOffset.TryParse(dateRaw, out var dto3))
                    occurred = dto3;
            }

            decimal? amount = null;
            if (decimal.TryParse(amountRaw, NumberStyles.Number, CultureInfo.InvariantCulture, out var am))
                amount = am;

            var errors = TransactionValidation.Validate(customerId, occurred, amount, currency, sourceChannel, utcNow);
            if (errors.Count > 0)
            {
                rowResults.Add(new BatchRowResult
                {
                    RowNumber = rowNumber,
                    Status = BatchRowStatus.Rejected,
                    Errors = errors.ToList()
                });
                continue;
            }

            var fp = fingerprintService.Compute(
                customerId,
                occurred!.Value,
                amount!.Value,
                currency!,
                sourceChannel);

            pending.Add(new PendingRow(rowNumber, new IngestedTransaction
            {
                Id = Guid.NewGuid(),
                CustomerId = customerId.Trim(),
                OccurredAtUtc = occurred.Value.UtcDateTime,
                Amount = decimal.Round(amount.Value, 4, MidpointRounding.AwayFromZero),
                Currency = currency!.Trim().ToUpperInvariant(),
                SourceChannel = sourceChannel.Trim(),
                Fingerprint = fp,
                CreatedAtUtc = utcNow.UtcDateTime
            }));
        }

        for (var i = 0; i < pending.Count; i += InsertChunkSize)
        {
            var chunk = pending.Skip(i).Take(InsertChunkSize).ToList();
            var rowIsDuplicate = await InsertChunkAsync(chunk, cancellationToken);
            for (var j = 0; j < chunk.Count; j++)
            {
                var status = rowIsDuplicate[j] ? BatchRowStatus.Duplicate : BatchRowStatus.Accepted;
                rowResults.Add(new BatchRowResult { RowNumber = chunk[j].RowNumber, Status = status });
            }
        }

        var rejected = rowResults.Count(r => r.Status == BatchRowStatus.Rejected);
        var dupCount = rowResults.Count(r => r.Status == BatchRowStatus.Duplicate);
        var acceptedCount = rowResults.Count(r => r.Status == BatchRowStatus.Accepted);

        return new BatchIngestResponse
        {
            TotalRows = rowResults.Count,
            AcceptedRows = acceptedCount,
            RejectedRows = rejected,
            DuplicateRows = dupCount,
            RowResults = rowResults.OrderBy(r => r.RowNumber).ToList()
        };
    }

    /// <summary>
    /// Returns a duplicate flag per chunk row (already in DB or repeated within chunk; first unique is not duplicate).
    /// Inserts via EF + transaction; on unique-index races, retries with a fresh read.
    /// </summary>
    private async Task<bool[]> InsertChunkAsync(IReadOnlyList<PendingRow> chunk, CancellationToken cancellationToken, int attempt = 0)
    {
        if (chunk.Count == 0)
            return Array.Empty<bool>();

        const int maxAttempts = 5;
        if (attempt >= maxAttempts)
            throw new InvalidOperationException("Failed to persist batch chunk after multiple retries due to concurrent writes.");

        var fps = chunk.Select(c => c.Entity.Fingerprint).ToList();
        var existingFingerprints = await db.IngestedTransactions.AsNoTracking()
            .Where(x => fps.Contains(x.Fingerprint))
            .Select(x => x.Fingerprint)
            .ToListAsync(cancellationToken);
        var existing = existingFingerprints.ToHashSet(StringComparer.Ordinal);

        var rowDup = new bool[chunk.Count];
        var seenInChunk = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < chunk.Count; i++)
        {
            var fp = chunk[i].Entity.Fingerprint;
            if (existing.Contains(fp))
            {
                rowDup[i] = true;
                continue;
            }

            if (!seenInChunk.Add(fp))
                rowDup[i] = true;
        }

        var toInsert = new List<IngestedTransaction>();
        for (var i = 0; i < chunk.Count; i++)
        {
            if (!rowDup[i])
                toInsert.Add(chunk[i].Entity);
        }

        if (toInsert.Count == 0)
            return rowDup;

        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await db.IngestedTransactions.AddRangeAsync(toInsert, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync(cancellationToken);
            db.ChangeTracker.Clear();
            return await InsertChunkAsync(chunk, cancellationToken, attempt + 1);
        }

        return rowDup;
    }

    private static string MapHeader(string normalized) => normalized switch
    {
        "customerid" => "CustomerId",
        "transactiondate" => "TransactionDate",
        "amount" => "Amount",
        "currency" => "Currency",
        "sourcechannel" => "SourceChannel",
        _ => normalized
    };

    private sealed record PendingRow(int RowNumber, IngestedTransaction Entity);
}
