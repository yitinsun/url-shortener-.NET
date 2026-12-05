using System.Text.Json;

namespace UrlShortener.Api.Web;

public sealed class SanitizeMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (!HttpMethods.IsPost(context.Request.Method) || context.Request.Path.Value != "/api/v1/shorten")
        {
            await next(context);
            return;
        }

        context.Request.EnableBuffering();
        string text;
        using (var reader = new StreamReader(context.Request.Body, System.Text.Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true))
        {
            text = await reader.ReadToEndAsync(context.RequestAborted);
        }

        context.Request.Body.Position = 0;
        var longUrl = ReadLongUrl(text);
        if (longUrl is not null && HtmlSanitizer.LooksUnsafe(longUrl))
        {
            throw new SanitizationException("longUrl failed HTML sanitization");
        }

        await next(context);
    }

    private static string? ReadLongUrl(string text)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            if (!document.RootElement.TryGetProperty("longUrl", out var property) || property.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            return property.GetString();
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
