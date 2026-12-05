using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace UrlShortener.Web.Pages;

public sealed class IndexModel(ShortenClient client) : PageModel
{
    [BindProperty(Name = "longUrl")]
    public string LongUrl { get; set; } = "";

    [BindProperty(Name = "ttlInDays")]
    public string TtlInDays { get; set; } = "";

    public string? Error { get; private set; }

    public ShortenSuccess? Result { get; private set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var outcome = await client.CreateAsync(LongUrl, TtlInDays, cancellationToken);
        LongUrl = outcome.LongUrl;
        TtlInDays = outcome.TtlText;
        Error = outcome.Error;
        Result = outcome.Success;
        return Page();
    }
}
