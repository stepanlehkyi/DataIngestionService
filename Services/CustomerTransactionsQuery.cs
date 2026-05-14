using DataIngestionService.Contracts;
using DataIngestionService.Data;
using Microsoft.EntityFrameworkCore;

namespace DataIngestionService.Services;

public sealed class TransactionListFilter
{
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
    public string? Currency { get; init; }
    public string? SourceChannel { get; init; }
    public decimal? MinAmount { get; init; }
    public decimal? MaxAmount { get; init; }
}

public interface ICustomerTransactionsQuery
{
    Task<PagedResult<TransactionQueryDto>> ListAsync(
        string customerId,
        int page,
        int pageSize,
        TransactionListFilter filter,
        CancellationToken cancellationToken);
}

public sealed class CustomerTransactionsQuery(AppDbContext db) : ICustomerTransactionsQuery
{
    public async Task<PagedResult<TransactionQueryDto>> ListAsync(
        string customerId,
        int page,
        int pageSize,
        TransactionListFilter filter,
        CancellationToken cancellationToken)
    {
        var q = db.IngestedTransactions.AsNoTracking().Where(x => x.CustomerId == customerId);

        if (filter.From is not null)
            q = q.Where(x => x.OccurredAtUtc >= filter.From.Value.UtcDateTime);
        if (filter.To is not null)
            q = q.Where(x => x.OccurredAtUtc <= filter.To.Value.UtcDateTime);
        if (!string.IsNullOrWhiteSpace(filter.Currency))
        {
            var c = filter.Currency.Trim().ToUpperInvariant();
            q = q.Where(x => x.Currency == c);
        }

        if (!string.IsNullOrWhiteSpace(filter.SourceChannel))
        {
            var ch = filter.SourceChannel.Trim();
            q = q.Where(x => x.SourceChannel == ch);
        }

        if (filter.MinAmount is not null)
            q = q.Where(x => x.Amount >= filter.MinAmount.Value);
        if (filter.MaxAmount is not null)
            q = q.Where(x => x.Amount <= filter.MaxAmount.Value);

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(x => x.OccurredAtUtc)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new TransactionQueryDto
            {
                Id = x.Id,
                CustomerId = x.CustomerId,
                OccurredAt = new DateTimeOffset(DateTime.SpecifyKind(x.OccurredAtUtc, DateTimeKind.Utc)),
                Amount = x.Amount,
                Currency = x.Currency,
                SourceChannel = x.SourceChannel,
                CreatedAt = new DateTimeOffset(DateTime.SpecifyKind(x.CreatedAtUtc, DateTimeKind.Utc))
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<TransactionQueryDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }
}
