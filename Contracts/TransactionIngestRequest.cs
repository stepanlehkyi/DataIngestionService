namespace DataIngestionService.Contracts;

public sealed class TransactionIngestRequest
{
    public string CustomerId { get; set; } = string.Empty;

    /// <summary>ISO 8601 or compatible format; stored as UTC.</summary>
    public DateTimeOffset? OccurredAt { get; set; }

    public decimal? Amount { get; set; }

    public string? Currency { get; set; }

    public string SourceChannel { get; set; } = string.Empty;
}
