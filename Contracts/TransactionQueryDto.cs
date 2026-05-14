namespace DataIngestionService.Contracts;

public sealed class TransactionQueryDto
{
    public Guid Id { get; init; }
    public string CustomerId { get; init; } = string.Empty;
    public DateTimeOffset OccurredAt { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = string.Empty;
    public string SourceChannel { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
}
