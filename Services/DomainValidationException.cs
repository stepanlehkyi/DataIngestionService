namespace DataIngestionService.Services;

public sealed class DomainValidationException(IReadOnlyList<string> errors) : Exception("Validation failed.")
{
    public IReadOnlyList<string> Errors { get; } = errors;
}
