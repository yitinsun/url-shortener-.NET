using UrlShortener.Api.Models;
using UrlShortener.Api.Repositories;

namespace UrlShortener.Api.Services;

public sealed class UrlValidationException : ArgumentException
{
    public UrlValidationException(string message) : base(message)
    {
    }
}

public sealed class ResourceNotFoundException : Exception
{
    public ResourceNotFoundException(string shortCode) : base(shortCode)
    {
    }
}

public sealed class UrlShortenerService(IUrlMappingRepository repository, AppSettings settings, TimeProvider clock)
{
    public const int DefaultTtlDays = 730;

    public async Task<UrlMapping> CreateAsync(string? longUrl, int? ttlInDays, CancellationToken cancellationToken)
    {
        var url = ValidateUrl(longUrl);
        var ttl = ValidateTtl(ttlInDays);
        var now = clock.GetUtcNow().UtcDateTime;
        var existing = await repository.FindActiveByLongUrlAsync(url, now, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        return await repository.InsertAsync(url, now.AddDays(ttl), cancellationToken);
    }

    public async Task<UrlMapping> ResolveAsync(string shortCode, CancellationToken cancellationToken)
    {
        var row = await repository.FindByShortCodeAsync(shortCode, cancellationToken);
        if (row is null || row.ExpiresAt <= clock.GetUtcNow().UtcDateTime)
        {
            throw new ResourceNotFoundException(shortCode);
        }

        return row;
    }

    private string ValidateUrl(string? longUrl)
    {
        if (string.IsNullOrEmpty(longUrl))
        {
            throw new UrlValidationException("longUrl is required");
        }

        if (longUrl.Length > 2048)
        {
            throw new UrlValidationException("longUrl must be at most 2048 characters");
        }

        if (!Uri.TryCreate(longUrl, UriKind.Absolute, out var parsed)
            || (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps)
            || string.IsNullOrEmpty(parsed.Host))
        {
            throw new UrlValidationException("longUrl must be an absolute http or https URL");
        }

        if (Uri.TryCreate(settings.BaseUrl, UriKind.Absolute, out var own)
            && string.Equals(parsed.Host, own.Host, StringComparison.OrdinalIgnoreCase))
        {
            throw new UrlValidationException("longUrl must not target this service");
        }

        return longUrl;
    }

    private static int ValidateTtl(int? ttlInDays)
    {
        if (ttlInDays is null)
        {
            return DefaultTtlDays;
        }

        if (ttlInDays is < 1 or > 3650)
        {
            throw new UrlValidationException("ttlInDays must be an integer from 1 to 3650");
        }

        return ttlInDays.Value;
    }
}
