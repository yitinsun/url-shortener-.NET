using AngleSharp.Html.Parser;

namespace UrlShortener.Api.Web;

public static class HtmlSanitizer
{
    public static bool LooksUnsafe(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        var document = new HtmlParser().ParseDocument(value);
        foreach (var element in document.All)
        {
            if (element.LocalName is "html" or "head" or "body")
            {
                continue;
            }

            return true;
        }

        return false;
    }
}
