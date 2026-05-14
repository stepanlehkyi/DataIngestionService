using DataIngestionService.Services;

namespace DataIngestionService.Tests;

public sealed class TransactionValidationTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 13, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Validate_AcceptsMinimalValidPayload()
    {
        var errors = TransactionValidation.Validate("cust-1", Now, 12.34m, "USD", "web", Now);
        Assert.Empty(errors);
    }

    [Theory]
    [InlineData(0)]
    public void Validate_RejectsZeroAmount(decimal amount)
    {
        var errors = TransactionValidation.Validate("cust-1", Now, amount, "USD", "web", Now);
        Assert.Contains(errors, e => e.Contains("Amount", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validate_RejectsBadCurrency()
    {
        var errors = TransactionValidation.Validate("cust-1", Now, 1m, "US", "web", Now);
        Assert.Contains(errors, e => e.Contains("Currency", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validate_RejectsFarFutureDate()
    {
        var errors = TransactionValidation.Validate("cust-1", Now.AddDays(2), 1m, "USD", "web", Now);
        Assert.NotEmpty(errors);
    }
}
