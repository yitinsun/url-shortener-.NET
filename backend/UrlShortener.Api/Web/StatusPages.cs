using System.Net;

namespace UrlShortener.Api.Web;

public static class StatusPages
{
    public static string NotFound(string path)
    {
        var safePath = WebUtility.HtmlEncode(path);
        return "<!DOCTYPE html>"
            + "<html lang=\"en\"><head><meta charset=\"utf-8\"><title>Link not found</title></head>"
            + "<body style=\"background:#ffffff;color:#111111;font-family:sans-serif\">"
            + "<h1>Link not found</h1>"
            + "<p>This address is not an active short link.</p>"
            + $"<p>Path: {safePath}</p>"
            + "<p>Legal paths: "
            + "<a href=\"/api/v1/shorten\">POST /api/v1/shorten</a>, "
            + "<a href=\"/docs\">/docs</a>, "
            + "<a href=\"/short/{code}\">/short/{code}</a>."
            + "</p></body></html>";
    }
}
