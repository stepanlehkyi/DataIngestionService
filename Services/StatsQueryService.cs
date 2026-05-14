using DataIngestionService.Contracts;
using DataIngestionService.Data;
using Microsoft.EntityFrameworkCore;

namespace DataIngestionService.Services;

public interface IStatsQueryService
{
    Task<StatsSummaryResponse> GetSummaryAsync(CancellationToken cancellationToken);
}

public sealed class StatsQueryService(AppDbContext db) : IStatsQueryService
{
    public async Task<StatsSummaryResponse> GetSummaryAsync(CancellationToken cancellationToken)
    {
        var total = await db.IngestedTransactions.LongCountAsync(cancellationToken);
        if (total == 0)
        {
            return new StatsSummaryResponse
            {
                TotalTransactions = 0,
                DistinctCustomers = 0,
                TotalsByCurrency = Array.Empty<CurrencyAggregate>(),
                TopChannels = Array.Empty<ChannelAggregate>()
            };
        }

        var distinctCustomers = await db.IngestedTransactions.Select(x => x.CustomerId).Distinct().LongCountAsync(cancellationToken);
        var oldest = await db.IngestedTransactions.MinAsync(x => x.OccurredAtUtc, cancellationToken);
        var newest = await db.IngestedTransactions.MaxAsync(x => x.OccurredAtUtc, cancellationToken);

        var byCurrency = await db.IngestedTransactions
            .GroupBy(x => x.Currency)
            .Select(g => new CurrencyAggregate
            {
                Currency = g.Key,
                Count = g.LongCount(),
                TotalAmount = g.Sum(x => x.Amount)
            })
            .OrderByDescending(x => x.Count)
            .ToListAsync(cancellationToken);

        var topChannels = await db.IngestedTransactions
            .GroupBy(x => x.SourceChannel)
            .Select(g => new ChannelAggregate { SourceChannel = g.Key, Count = g.LongCount() })
            .OrderByDescending(x => x.Count)
            .Take(10)
            .ToListAsync(cancellationToken);

        return new StatsSummaryResponse
        {
            TotalTransactions = total,
            DistinctCustomers = distinctCustomers,
            OldestTransaction = new DateTimeOffset(DateTime.SpecifyKind(oldest, DateTimeKind.Utc)),
            NewestTransaction = new DateTimeOffset(DateTime.SpecifyKind(newest, DateTimeKind.Utc)),
            TotalsByCurrency = byCurrency,
            TopChannels = topChannels
        };
    }
}
