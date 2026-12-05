using Microsoft.AspNetCore.Mvc;
using UrlShortener.Web;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages(options =>
{
    options.Conventions.ConfigureFilter(new IgnoreAntiforgeryTokenAttribute());
});
builder.Services.AddSingleton<ApiHandlerHolder>();
builder.Services.AddSingleton(sp =>
{
    var holder = sp.GetRequiredService<ApiHandlerHolder>();
    var origin = builder.Configuration["API_ORIGIN"];
    if (string.IsNullOrWhiteSpace(origin))
    {
        origin = "http://localhost:8080";
    }

    var client = new HttpClient(holder.Handler, disposeHandler: false)
    {
        BaseAddress = new Uri(origin.TrimEnd('/') + "/"),
        Timeout = TimeSpan.FromSeconds(10),
    };
    return new ShortenClient(client);
});

var app = builder.Build();
app.UseStaticFiles();
app.MapWhen(
    context => context.Request.Path.StartsWithSegments("/api"),
    branch => branch.Run(ForwardApiAsync));
app.MapRazorPages();
app.MapFallbackToPage("/NotFound");
app.Run();

static async Task ForwardApiAsync(HttpContext context)
{
    var holder = context.RequestServices.GetRequiredService<ApiHandlerHolder>();
    var origin = context.RequestServices.GetRequiredService<IConfiguration>()["API_ORIGIN"];
    if (string.IsNullOrWhiteSpace(origin))
    {
        origin = "http://localhost:8080";
    }

    using var client = new HttpClient(holder.Handler, disposeHandler: false)
    {
        BaseAddress = new Uri(origin.TrimEnd('/') + "/"),
        Timeout = TimeSpan.FromSeconds(10),
    };
    var target = new Uri(client.BaseAddress!, context.Request.Path.Value!.TrimStart('/') + context.Request.QueryString);
    var outbound = new HttpRequestMessage(new HttpMethod(context.Request.Method), target);
    if (context.Request.ContentLength is > 0)
    {
        outbound.Content = new StreamContent(context.Request.Body);
        if (!string.IsNullOrEmpty(context.Request.ContentType))
        {
            outbound.Content.Headers.TryAddWithoutValidation("Content-Type", context.Request.ContentType);
        }
    }

    using var response = await client.SendAsync(outbound, HttpCompletionOption.ResponseHeadersRead, context.RequestAborted);
    context.Response.StatusCode = (int)response.StatusCode;
    foreach (var header in response.Content.Headers)
    {
        context.Response.Headers[header.Key] = header.Value.ToArray();
    }

    context.Response.Headers.Remove("transfer-encoding");
    await response.Content.CopyToAsync(context.Response.Body);
}

public partial class Program;
