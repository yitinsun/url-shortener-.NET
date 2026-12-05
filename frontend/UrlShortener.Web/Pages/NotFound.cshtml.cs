using Microsoft.AspNetCore.Mvc.RazorPages;

namespace UrlShortener.Web.Pages;

public sealed class NotFoundModel : PageModel
{
    public void OnGet()
    {
        Response.StatusCode = StatusCodes.Status404NotFound;
    }
}
