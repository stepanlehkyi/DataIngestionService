namespace DataIngestionService.Contracts;

public sealed class BatchIngestResponse
{
    public int TotalRows { get; init; }
    public int AcceptedRows { get; init; }
    public int RejectedRows { get; init; }
    public int DuplicateRows { get; init; }
    public IReadOnlyList<BatchRowResult> RowResults { get; init; } = Array.Empty<BatchRowResult>();
}

public sealed class BatchRowResult
{
    public int RowNumber { get; init; }
    public BatchRowStatus Status { get; init; }
    public IReadOnlyList<string>? Errors { get; init; }
}

public enum BatchRowStatus
{
    Accepted = 0,
    Rejected = 1,
    Duplicate = 2
}
