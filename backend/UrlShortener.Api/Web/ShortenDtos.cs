namespace UrlShortener.Api.Web;

public sealed record ShortenRequest(string? LongUrl, int? TtlInDays);

public sealed record ShortenResponse(string LongUrl, string ShortUrl, string ShortCode, string ExpiresAt);

public sealed record ErrorResponse(int Status, string Error, string Message, string? ShortCode);
