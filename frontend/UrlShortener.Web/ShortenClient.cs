using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace UrlShortener.Web;

public sealed record ShortenSuccess(string LongUrl, string ShortUrl, string ShortCode, string ExpiresAt, string ExpiresLabel);

public sealed record ShortenOutcome(string LongUrl, string TtlText, string? Error, ShortenSuccess? Success);

public sealed class ApiHandlerHolder
{
    public HttpMessageHandler Handler { get; set; } = new SocketsHttpHandler();
}

public sealed class ShortenClient(HttpClient http)
{
    public const string Network = "The link service could not be reached.";
    public const string Unavailable = "The link service is unavailable. Try again in a moment.";

    public async Task<ShortenOutcome> CreateAsync(string longUrl, string? ttlText, CancellationToken cancellationToken)
    {
        var typed = ttlText ?? "";
        var (cleaned, ttl, error) = Validate(longUrl ?? "", typed);
        if (error is not null)
        {
            return new ShortenOutcome(longUrl ?? "", typed, error, null);
        }

        var payload = new Dictionary<string, object> { ["longUrl"] = cleaned };
        if (ttl is not null)
        {
            payload["ttlInDays"] = ttl.Value;
        }

        HttpResponseMessage response;
        try
        {
            response = await http.PostAsJsonAsync("api/v1/shorten", payload, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return new ShortenOutcome(cleaned, typed, Network, null);
        }
        catch (TaskCanceledException)
        {
            return new ShortenOutcome(cleaned, typed, Network, null);
        }

        var media = response.Content.Headers.ContentType?.MediaType ?? "";
        if (media.Contains("html", StringComparison.OrdinalIgnoreCase) || !media.Contains("json", StringComparison.OrdinalIgnoreCase))
        {
            return new ShortenOutcome(cleaned, typed, Network, null);
        }

        JsonElement json;
        try
        {
            json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        }
        catch (JsonException)
        {
            return new ShortenOutcome(cleaned, typed, Network, null);
        }

        if (json.ValueKind != JsonValueKind.Object)
        {
            return new ShortenOutcome(cleaned, typed, Network, null);
        }

        if (response.StatusCode == HttpStatusCode.Created)
        {
            var expiresAt = ReadString(json, "expiresAt");
            return new ShortenOutcome(
                ReadString(json, "longUrl") is { Length: > 0 } returned ? returned : cleaned,
                typed,
                null,
                new ShortenSuccess(
                    ReadString(json, "longUrl") is { Length: > 0 } longValue ? longValue : cleaned,
                    ReadString(json, "shortUrl"),
                    ReadString(json, "shortCode"),
                    expiresAt,
                    FormatExpires(expiresAt)));
        }

        var message = json.TryGetProperty("message", out var messageValue) && messageValue.ValueKind == JsonValueKind.String
            ? messageValue.GetString()
            : null;
        if (response.StatusCode == HttpStatusCode.ServiceUnavailable)
        {
            return new ShortenOutcome(cleaned, typed, string.IsNullOrEmpty(message) ? Unavailable : message, null);
        }

        if (response.StatusCode == HttpStatusCode.BadRequest && !string.IsNullOrEmpty(message))
        {
            return new ShortenOutcome(cleaned, typed, message, null);
        }

        return new ShortenOutcome(cleaned, typed, Network, null);
    }

    public static string FormatExpires(string value)
    {
        if (!DateTime.TryParseExact(value, "yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var parsed))
        {
            return value;
        }

        return parsed.ToString("dd MMM yyyy, HH:mm:ss", CultureInfo.InvariantCulture) + " UTC";
    }

    private static (string Cleaned, int? Ttl, string? Error) Validate(string longUrl, string ttlText)
    {
        var cleaned = longUrl.Trim();
        if (cleaned.Length == 0)
        {
            return (cleaned, null, "Long URL is required.");
        }

        if (cleaned.Length > 2048)
        {
            return (cleaned, null, "Long URL must be at most 2048 characters.");
        }

        if (!Uri.TryCreate(cleaned, UriKind.Absolute, out var parsed)
            || (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps)
            || string.IsNullOrEmpty(parsed.Host))
        {
            return (cleaned, null, "Long URL must start with http:// or https://.");
        }

        var ttlRaw = ttlText.Trim();
        if (ttlRaw.Length == 0)
        {
            return (cleaned, null, null);
        }

        if (!int.TryParse(ttlRaw, NumberStyles.None, CultureInfo.InvariantCulture, out var ttl) || ttl is < 1 or > 3650)
        {
            return (cleaned, null, "Lifetime must be a whole number of days from 1 to 3650.");
        }

        return (cleaned, ttl, null);
    }

    private static string ReadString(JsonElement json, string name)
    {
        return json.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? ""
            : "";
    }
}
