using System.Data.Common;
using System.Text.Json;
using UrlShortener.Api.Services;

namespace UrlShortener.Api.Web;

public static class ShortenEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapPost("/api/v1/shorten", CreateAsync)
            .WithName("shorten")
            .WithTags("Shorten")
            .Accepts<ShortenRequest>("application/json")
            .Produces<ShortenResponse>(StatusCodes.Status201Created)
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponse>(StatusCodes.Status503ServiceUnavailable);
        app.MapGet("/short/{shortCode}", RedirectAsync).ExcludeFromDescription();
    }

    private static async Task<IResult> CreateAsync(HttpContext http, UrlShortenerService service, AppSettings settings, CancellationToken cancellationToken)
    {
        ShortenRequest? body;
        try
        {
            body = await http.Request.ReadFromJsonAsync<ShortenRequest>(cancellationToken);
        }
        catch (JsonException)
        {
            return ApiErrors.Json(400, "Invalid request");
        }

        if (body is null)
        {
            return ApiErrors.Json(400, "Invalid request");
        }

        try
        {
            var row = await service.CreateAsync(body.LongUrl, body.TtlInDays, cancellationToken);
            var payload = new ShortenResponse(
                row.LongUrl,
                $"{settings.BaseUrl}/short/{row.ShortCode}",
                row.ShortCode,
                row.ExpiresAt.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'"));
            return Results.Json(payload, statusCode: StatusCodes.Status201Created);
        }
        catch (UrlValidationException exception)
        {
            return ApiErrors.Json(400, exception.Message);
        }
        catch (DbException)
        {
            return ApiErrors.Json(503, "The database is unavailable");
        }
    }

    private static async Task<IResult> RedirectAsync(string shortCode, HttpContext http, UrlShortenerService service, CancellationToken cancellationToken)
    {
        try
        {
            var row = await service.ResolveAsync(shortCode, cancellationToken);
            return Results.Redirect(row.LongUrl, permanent: false);
        }
        catch (ResourceNotFoundException)
        {
            return Results.Content(StatusPages.NotFound(http.Request.Path), "text/html", statusCode: StatusCodes.Status404NotFound);
        }
    }
}
