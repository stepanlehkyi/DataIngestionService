using DataIngestionService.Data;
using DataIngestionService.Services;
using Microsoft.EntityFrameworkCore;

namespace DataIngestionService.Tests;

public sealed class StatsQueryServiceTests
{
    [Fact]
    public async Task GetSummaryAsync_ReturnsAggregates()
    {
        await using var db = await CreateDbAsync();
        db.IngestedTransactions.AddRange(
            new IngestedTransaction
            {
                Id = Guid.NewGuid(),
                CustomerId = "a",
                OccurredAtUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                Amount = 10m,
                Currency = "USD",
                SourceChannel = "web",
                Fingerprint = "A",
                CreatedAtUtc = DateTime.UtcNow
            },
            new IngestedTransaction
            {
                Id = Guid.NewGuid(),
                CustomerId = "b",
                OccurredAtUtc = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc),
                Amount = 5m,
                Currency = "USD",
                SourceChannel = "api",
                Fingerprint = "B",
                CreatedAtUtc = DateTime.UtcNow
            });
        await db.SaveChangesAsync();

        var sut = new StatsQueryService(db);
        var stats = await sut.GetSummaryAsync(CancellationToken.None);

        Assert.Equal(2, stats.TotalTransactions);
        Assert.Equal(2, stats.DistinctCustomers);
        var usd = Assert.Single(stats.TotalsByCurrency, x => x.Currency == "USD");
        Assert.Equal(2, usd.Count);
        Assert.Equal(15m, usd.TotalAmount);
    }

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
