using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Data;
using UrlShortener.Api.Encoding;
using UrlShortener.Api.Models;

namespace UrlShortener.Api.Repositories;

public interface IUrlMappingRepository
{
    Task<UrlMapping?> FindByShortCodeAsync(string shortCode, CancellationToken cancellationToken);

    Task<UrlMapping?> FindActiveByLongUrlAsync(string longUrl, DateTime now, CancellationToken cancellationToken);

    Task<UrlMapping> InsertAsync(string longUrl, DateTime expiresAt, CancellationToken cancellationToken);
}

public sealed class UrlMappingRepository(UrlShortenerDbContext db) : IUrlMappingRepository
{
    public Task<UrlMapping?> FindByShortCodeAsync(string shortCode, CancellationToken cancellationToken)
    {
        return db.UrlMappings.FirstOrDefaultAsync(row => row.ShortCode == shortCode, cancellationToken);
    }

    public async Task<UrlMapping?> FindActiveByLongUrlAsync(string longUrl, DateTime now, CancellationToken cancellationToken)
    {
        var prefix = longUrl.Length <= 255 ? longUrl : longUrl[..255];
        var rows = await db.UrlMappings
            .Where(row => row.LongUrl.StartsWith(prefix) && row.ExpiresAt > now)
            .ToListAsync(cancellationToken);

        foreach (var row in rows)
        {
            if (row.LongUrl == longUrl)
            {
                return row;
            }
        }

        return null;
    }

    public async Task<UrlMapping> InsertAsync(string longUrl, DateTime expiresAt, CancellationToken cancellationToken)
    {
        var row = new UrlMapping
        {
            LongUrl = longUrl,
            ShortCode = Guid.NewGuid().ToString("N")[..10],
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = expiresAt,
        };

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.UrlMappings.Add(row);
        await db.SaveChangesAsync(cancellationToken);
        row.ShortCode = Base62.Encode(row.Id);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return row;
    }
}
