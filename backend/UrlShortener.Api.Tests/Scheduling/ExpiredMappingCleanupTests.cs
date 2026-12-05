using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UrlShortener.Api.Data;
using UrlShortener.Api.Models;
using UrlShortener.Api.Scheduling;

namespace UrlShortener.Api.Tests.Scheduling;

public class ExpiredMappingCleanupTests
{
    [Fact]
    public async Task Purge_deletes_only_rows_before_the_cutoff_in_batches()
    {
        await using var connection = new SqliteConnection("Data Source=cleanup;Mode=Memory;Cache=Shared");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<UrlShortenerDbContext>().UseSqlite(connection).Options;
        await using var db = new UrlShortenerDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var cutoff = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        db.UrlMappings.AddRange(
            Row("https://example.com/a", "aaaa", cutoff.AddMinutes(-3)),
            Row("https://example.com/b", "bbbb", cutoff.AddMinutes(-2)),
            Row("https://example.com/c", "cccc", cutoff.AddMinutes(-1)),
            Row("https://example.com/d", "dddd", cutoff.AddMinutes(5)));
        await db.SaveChangesAsync();

        var removed = await ExpiredMappingCleanup.PurgeAsync(db, cutoff, batchSize: 2);

        Assert.Equal(3, removed);
        var remaining = await db.UrlMappings.SingleAsync();
        Assert.Equal("dddd", remaining.ShortCode);
    }

    [Fact]
    public async Task Hosted_service_purges_once_and_stops_when_cancelled()
    {
        await using var connection = new SqliteConnection("Data Source=cleanup-host;Mode=Memory;Cache=Shared");
        await connection.OpenAsync();
        var services = new ServiceCollection();
        services.AddDbContext<UrlShortenerDbContext>(options => options.UseSqlite(connection));
        await using var provider = services.BuildServiceProvider();
        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<UrlShortenerDbContext>();
            await db.Database.EnsureCreatedAsync();
            db.UrlMappings.Add(Row("https://example.com/old", "old1", DateTime.UtcNow.AddMinutes(-5)));
            await db.SaveChangesAsync();
        }

        var service = new ExpiredMappingCleanupService(provider.GetRequiredService<IServiceScopeFactory>(), TimeProvider.System)
        {
            Interval = TimeSpan.FromMilliseconds(30),
        };
        await service.StartAsync(CancellationToken.None);
        var remaining = 1;
        for (var attempt = 0; attempt < 40 && remaining > 0; attempt++)
        {
            await Task.Delay(50);
            await using var check = provider.CreateAsyncScope();
            remaining = await check.ServiceProvider.GetRequiredService<UrlShortenerDbContext>().UrlMappings.CountAsync();
        }

        await service.StopAsync(CancellationToken.None);
        Assert.Equal(0, remaining);
    }

    private static UrlMapping Row(string url, string code, DateTime expiresAt) => new()
    {
        LongUrl = url,
        ShortCode = code,
        CreatedAt = expiresAt.AddDays(-1),
        ExpiresAt = expiresAt,
    };
}
