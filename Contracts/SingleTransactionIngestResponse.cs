namespace DataIngestionService.Contracts;

public sealed class SingleTransactionIngestResponse
{
    public Guid Id { get; init; }
    public string Fingerprint { get; init; } = string.Empty;
    public bool IsDuplicate { get; init; }
}
