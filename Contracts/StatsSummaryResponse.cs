namespace DataIngestionService.Contracts;

public sealed class StatsSummaryResponse
{
    public long TotalTransactions { get; init; }
    public long DistinctCustomers { get; init; }
    public DateTimeOffset? OldestTransaction { get; init; }
    public DateTimeOffset? NewestTransaction { get; init; }
    public IReadOnlyList<CurrencyAggregate> TotalsByCurrency { get; init; } = Array.Empty<CurrencyAggregate>();
    public IReadOnlyList<ChannelAggregate> TopChannels { get; init; } = Array.Empty<ChannelAggregate>();
}

public sealed class CurrencyAggregate
{
    public string Currency { get; init; } = string.Empty;
    public long Count { get; init; }
    public decimal TotalAmount { get; init; }
}

public sealed class ChannelAggregate
{
    public string SourceChannel { get; init; } = string.Empty;
    public long Count { get; init; }
}
