namespace UrlShortener.Api.Web;

public sealed class LegalPathMiddleware(RequestDelegate next, AppSettings settings)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? "/";
        if (LegalPaths.IsLegal(context.Request.Method, path, settings.DocsEnabled))
        {
            await next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status404NotFound;
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.WriteAsync(StatusPages.NotFound(path));
    }
}
