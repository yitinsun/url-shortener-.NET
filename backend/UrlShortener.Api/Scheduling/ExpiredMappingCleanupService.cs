using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Data;

namespace UrlShortener.Api.Scheduling;

public static class ExpiredMappingCleanup
{
    public static async Task<int> PurgeAsync(
        UrlShortenerDbContext db,
        DateTime cutoff,
        int batchSize = 1000,
        CancellationToken cancellationToken = default)
    {
        var total = 0;
        while (true)
        {
            var ids = await db.UrlMappings
                .Where(row => row.ExpiresAt < cutoff)
                .OrderBy(row => row.Id)
                .Select(row => row.Id)
                .Take(batchSize)
                .ToListAsync(cancellationToken);

            if (ids.Count == 0)
            {
                break;
            }

            var removed = await db.UrlMappings
                .Where(row => ids.Contains(row.Id))
                .ExecuteDeleteAsync(cancellationToken);
            total += removed;

            if (ids.Count < batchSize)
            {
                break;
            }
        }

        return total;
    }
}

public sealed class ExpiredMappingCleanupService(IServiceScopeFactory scopes, TimeProvider clock) : BackgroundService
{
    public TimeSpan Interval { get; set; } = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<UrlShortenerDbContext>();
                await ExpiredMappingCleanup.PurgeAsync(db, clock.GetUtcNow().UtcDateTime, cancellationToken: stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}
