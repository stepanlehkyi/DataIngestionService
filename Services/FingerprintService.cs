using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace DataIngestionService.Services;

/// <summary>
/// Deduplication: same customer, time (UTC to second precision), amount, currency, channel.
/// </summary>
public interface IFingerprintService
{
    string Compute(string customerId, DateTimeOffset occurredAt, decimal amount, string currency, string sourceChannel);
}

public sealed class FingerprintService : IFingerprintService
{
    public string Compute(string customerId, DateTimeOffset occurredAt, decimal amount, string currency, string sourceChannel)
    {
        var normCustomer = NormalizeCustomer(customerId);
        var utc = occurredAt.UtcDateTime;
        var truncated = new DateTime(utc.Ticks - (utc.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);
        var amountStr = decimal.Round(amount, 4, MidpointRounding.AwayFromZero).ToString("0.0000", CultureInfo.InvariantCulture);
        var normCurrency = currency.Trim().ToUpperInvariant();
        var normChannel = sourceChannel.Trim().ToUpperInvariant();
        var payload = $"{normCustomer}|{truncated:O}|{amountStr}|{normCurrency}|{normChannel}";
        var bytes = Encoding.UTF8.GetBytes(payload);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }

    private static string NormalizeCustomer(string customerId)
    {
        var t = customerId.Trim();
        return t.ToUpperInvariant();
    }
}
