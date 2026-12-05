namespace UrlShortener.Api.Web;

public sealed class SanitizationException(string message) : Exception(message);

public static class ApiErrors
{
    public static IResult Json(int status, string message)
    {
        var error = status switch
        {
            503 => "Service Unavailable",
            _ => "Bad Request",
        };

        return Results.Json(new ErrorResponse(status, error, message, null), statusCode: status);
    }
}
