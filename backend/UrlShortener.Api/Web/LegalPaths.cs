using System.Text.RegularExpressions;

namespace UrlShortener.Api.Web;

public static partial class LegalPaths
{
    public static bool IsLegal(string method, string path, bool docsEnabled)
    {
        if (string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase) && path == "/api/v1/shorten")
        {
            return true;
        }

        if (string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase) && ShortCode().IsMatch(path))
        {
            return true;
        }

        if (!docsEnabled || !string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return path == "/docs" || path.StartsWith("/docs/", StringComparison.Ordinal) || path == "/openapi.json";
    }

    [GeneratedRegex("^/short/[0-9A-Za-z]{1,10}$")]
    private static partial Regex ShortCode();
}
