using DataIngestionService.Services;

namespace DataIngestionService.Tests;

public sealed class FingerprintServiceTests
{
    private readonly FingerprintService _sut = new();

    [Fact]
    public void Compute_IsDeterministic_ForSameInputs()
    {
        var dto = new DateTimeOffset(2024, 6, 1, 12, 34, 56, 789, TimeSpan.FromHours(2));
        var a = _sut.Compute("cust-1", dto, 10.5m, "usd", "web");
        var b = _sut.Compute("cust-1", dto, 10.5m, "usd", "web");
        Assert.Equal(a, b);
    }

    [Fact]
    public void Compute_NormalizesCustomerCurrencyChannel_AndTruncatesSubsecond()
    {
        var withMs = new DateTimeOffset(2024, 6, 1, 10, 0, 0, 500, TimeSpan.Zero);
        var withoutMs = new DateTimeOffset(2024, 6, 1, 10, 0, 0, 0, TimeSpan.Zero);
        var a = _sut.Compute("  Abc  ", withMs, 1m, " eur ", " Mobile ");
        var b = _sut.Compute("abc", withoutMs, 1.0000m, "EUR", "MOBILE");
        Assert.Equal(a, b);
    }

    [Fact]
    public void Compute_DifferentAmount_YieldsDifferentFingerprint()
    {
        var t = new DateTimeOffset(2024, 1, 2, 3, 4, 5, TimeSpan.Zero);
        var a = _sut.Compute("c1", t, 1m, "USD", "WEB");
        var b = _sut.Compute("c1", t, 1.0001m, "USD", "WEB");
        Assert.NotEqual(a, b);
    }
}
