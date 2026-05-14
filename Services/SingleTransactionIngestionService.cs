using DataIngestionService.Contracts;
using DataIngestionService.Data;
using Microsoft.EntityFrameworkCore;

namespace DataIngestionService.Services;

public interface ISingleTransactionIngestionService
{
    Task<SingleTransactionIngestResponse> IngestAsync(TransactionIngestRequest request, CancellationToken cancellationToken);
}

public sealed class SingleTransactionIngestionService(
    AppDbContext db,
    IFingerprintService fingerprintService,
    TimeProvider timeProvider) : ISingleTransactionIngestionService
{
    public async Task<SingleTransactionIngestResponse> IngestAsync(TransactionIngestRequest request, CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow();
        var errors = TransactionValidation.Validate(
            request.CustomerId,
            request.OccurredAt,
            request.Amount,
            request.Currency,
            request.SourceChannel,
            utcNow);

        if (errors.Count > 0)
            throw new DomainValidationException(errors);

        var fp = fingerprintService.Compute(
            request.CustomerId,
            request.OccurredAt!.Value,
            request.Amount!.Value,
            request.Currency!,
            request.SourceChannel);

        var existing = await db.IngestedTransactions.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Fingerprint == fp, cancellationToken);
        if (existing is not null)
            return new SingleTransactionIngestResponse { Id = existing.Id, Fingerprint = fp, IsDuplicate = true };

        var entity = new IngestedTransaction
        {
            Id = Guid.NewGuid(),
            CustomerId = request.CustomerId.Trim(),
            OccurredAtUtc = request.OccurredAt.Value.UtcDateTime,
            Amount = decimal.Round(request.Amount.Value, 4, MidpointRounding.AwayFromZero),
            Currency = request.Currency!.Trim().ToUpperInvariant(),
            SourceChannel = request.SourceChannel.Trim(),
            Fingerprint = fp,
            CreatedAtUtc = utcNow.UtcDateTime
        };

        db.IngestedTransactions.Add(entity);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            var again = await db.IngestedTransactions.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Fingerprint == fp, cancellationToken);
            if (again is not null)
                return new SingleTransactionIngestResponse { Id = again.Id, Fingerprint = fp, IsDuplicate = true };
            throw;
        }

        return new SingleTransactionIngestResponse { Id = entity.Id, Fingerprint = fp, IsDuplicate = false };
    }
}
