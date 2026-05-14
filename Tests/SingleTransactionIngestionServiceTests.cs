using DataIngestionService.Contracts;
using DataIngestionService.Data;
using DataIngestionService.Services;
using Microsoft.EntityFrameworkCore;

namespace DataIngestionService.Tests;

public sealed class SingleTransactionIngestionServiceTests
{
    [Fact]
    public async Task IngestAsync_Duplicate_ReturnsExistingId()
    {
        await using var db = await CreateDbAsync();
        var fp = new FingerprintService();
        var fixedTime = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var sut = new SingleTransactionIngestionService(db, fp, fixedTime);

        var req = new TransactionIngestRequest
        {
            CustomerId = "c1",
            OccurredAt = new DateTimeOffset(2026, 1, 1, 13, 0, 0, TimeSpan.Zero),
            Amount = 10m,
            Currency = "usd",
            SourceChannel = "api"
        };

        var first = await sut.IngestAsync(req, CancellationToken.None);
        Assert.False(first.IsDuplicate);

        var second = await sut.IngestAsync(req, CancellationToken.None);
        Assert.True(second.IsDuplicate);
        Assert.Equal(first.Id, second.Id);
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

    private sealed class FakeTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
