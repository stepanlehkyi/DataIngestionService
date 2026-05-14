using System.Globalization;
using System.Text.RegularExpressions;

namespace DataIngestionService.Services;

public static class TransactionValidation
{
    private static readonly Regex CustomerIdPattern = new(@"^[\p{L}\p{N}\-_.:@/]{1,256}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex ChannelPattern = new(@"^[\p{L}\p{N}\-_. ]{1,128}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public const decimal MaxAbsAmount = 999_999_999_999.9999m;

    public static IReadOnlyList<string> Validate(
        string customerId,
        DateTimeOffset? occurredAt,
        decimal? amount,
        string? currency,
        string sourceChannel,
        DateTimeOffset utcNow)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(customerId))
            errors.Add("CustomerId is required.");
        else if (!CustomerIdPattern.IsMatch(customerId.Trim()))
            errors.Add("CustomerId has invalid format or length (1–256, letters, digits, -_.:@/).");

        if (occurredAt is null)
            errors.Add("Transaction date/time is required.");
        else
        {
            var o = occurredAt.Value;
            if (o < new DateTimeOffset(1970, 1, 1, 0, 0, 0, TimeSpan.Zero))
                errors.Add("Transaction date cannot be before 1970-01-01 UTC.");
            if (o > utcNow.AddDays(1))
                errors.Add("Transaction date cannot be more than 1 day in the future.");
        }

        if (amount is null)
            errors.Add("Amount is required.");
        else
        {
            if (amount.Value == 0m)
                errors.Add("Amount cannot be zero.");
            if (Math.Abs(amount.Value) > MaxAbsAmount)
                errors.Add($"Absolute amount cannot exceed {MaxAbsAmount.ToString(CultureInfo.InvariantCulture)}.");
        }

        if (string.IsNullOrWhiteSpace(currency))
            errors.Add("Currency is required.");
        else
        {
            var c = currency.Trim().ToUpperInvariant();
            if (c.Length != 3 || !c.All(char.IsLetter))
                errors.Add("Currency must be a 3-letter ISO 4217 code.");
        }

        if (string.IsNullOrWhiteSpace(sourceChannel))
            errors.Add("SourceChannel is required.");
        else if (!ChannelPattern.IsMatch(sourceChannel.Trim()))
            errors.Add("SourceChannel has invalid format (1–128, letters, digits, space, -_.).");

        return errors;
    }
}
