namespace DataIngestionService.Data;

/// <summary>
/// Persisted customer transaction after successful ingestion.
/// </summary>
public sealed class IngestedTransaction
{
    public Guid Id { get; set; }

    /// <summary>External customer identifier (e.g. CRM id).</summary>
    public string CustomerId { get; set; } = string.Empty;

    /// <summary>Transaction time in UTC.</summary>
    public DateTime OccurredAtUtc { get; set; }

    public decimal Amount { get; set; }

    /// <summary>ISO 4217, three letters.</summary>
    public string Currency { get; set; } = string.Empty;

    public string SourceChannel { get; set; } = string.Empty;

    /// <summary>SHA-256 over normalized fields; uniqueness enforces deduplication.</summary>
    public string Fingerprint { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }
}
