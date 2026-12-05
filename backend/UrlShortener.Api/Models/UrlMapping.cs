namespace UrlShortener.Api.Models;

public sealed class UrlMapping
{
    public long Id { get; set; }

    public string LongUrl { get; set; } = "";

    public string ShortCode { get; set; } = "";

    public DateTime CreatedAt { get; set; }

    public DateTime ExpiresAt { get; set; }
}
