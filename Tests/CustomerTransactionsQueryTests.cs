using DataIngestionService.Data;
using DataIngestionService.Services;
using Microsoft.EntityFrameworkCore;

namespace DataIngestionService.Tests;

public sealed class CustomerTransactionsQueryTests
{
    [Fact]
    public async Task ListAsync_FiltersByCurrency()
    {
        await using var db = await CreateDbAsync();
        db.IngestedTransactions.AddRange(
            Tx("c1", "USD", 1m, "A"),
            Tx("c1", "EUR", 2m, "B"));
        await db.SaveChangesAsync();

        var sut = new CustomerTransactionsQuery(db);
        var page = await sut.ListAsync("c1", 1, 10, new TransactionListFilter { Currency = "usd" }, CancellationToken.None);

        Assert.Equal(1, page.TotalCount);
        Assert.Equal("USD", page.Items[0].Currency);
    }

    private static IngestedTransaction Tx(string customer, string currency, decimal amount, string fp) => new()
    {
        Id = Guid.NewGuid(),
        CustomerId = customer,
        OccurredAtUtc = DateTime.UtcNow,
        Amount = amount,
        Currency = currency,
        SourceChannel = "web",
        Fingerprint = fp,
        CreatedAtUtc = DateTime.UtcNow
    };

    private static async Task<AppDbContext> CreateDbAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        return db;
    }
}
