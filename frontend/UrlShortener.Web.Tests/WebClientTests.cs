using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using UrlShortener.Web;

namespace UrlShortener.Web.Tests;

public class WebClientTests : IClassFixture<WebFactory>
{
    private const string LongUrl = "https://example.com/docs";
    private const string Expires = "2028-11-11T22:14:01Z";

    private readonly WebFactory factory;

    public WebClientTests(WebFactory factory)
    {
        this.factory = factory;
        factory.Handler.Calls.Clear();
        factory.Handler.Error = null;
        factory.Handler.Status = HttpStatusCode.Created;
        factory.Handler.Media = "application/json";
        factory.Handler.Body = JsonSerializer.Serialize(new
        {
            longUrl = LongUrl,
            shortUrl = "http://localhost:8080/short/3QkkP",
            shortCode = "3QkkP",
            expiresAt = Expires,
        });
    }

    [Fact]
    public async Task Blank_lifetime_omits_ttl()
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsync("/", Form(LongUrl, ""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (path, body) = factory.Handler.Calls[0];
        Assert.EndsWith("/api/v1/shorten", path);
        Assert.Equal("""{"longUrl":"https://example.com/docs"}""", body);
        Assert.DoesNotContain("ttlInDays", body);
    }

    [Fact]
    public async Task Lifetime_365_is_sent()
    {
        using var client = factory.CreateClient();
        await client.PostAsync("/", Form(LongUrl, "365"));

        Assert.Contains("\"ttlInDays\":365", factory.Handler.Calls[0].Body);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("example.com/docs", "")]
    [InlineData("0", "ttl")]
    public async Task Local_validation_skips_http_and_shows_an_error(string longUrl, string ttl)
    {
        if (ttl == "ttl")
        {
            longUrl = LongUrl;
            ttl = "0";
        }

        if (longUrl == "example.com/docs" && longUrl.Length < 20)
        {
            // keep the oversize case separate
        }

        using var client = factory.CreateClient();
        var response = await client.PostAsync("/", Form(longUrl, ttl));
        var text = await response.Content.ReadAsStringAsync();

        Assert.Empty(factory.Handler.Calls);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("class=\"error\"", text);
    }

    [Fact]
    public async Task Oversize_url_skips_http()
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsync("/", Form("https://example.com/" + new string('a', 2040), ""));
        var text = await response.Content.ReadAsStringAsync();

        Assert.Empty(factory.Handler.Calls);
        Assert.Contains("class=\"error\"", text);
    }

    [Fact]
    public async Task Created_link_is_shown()
    {
        using var client = factory.CreateClient();
        var text = await (await client.PostAsync("/", Form(LongUrl, ""))).Content.ReadAsStringAsync();

        Assert.Contains("Short link ready", text);
        Assert.Contains("http://localhost:8080/short/3QkkP", text);
        Assert.Contains("3QkkP", text);
        Assert.Contains(ShortenClient.FormatExpires(Expires), text);
        Assert.Contains("data-short-url=\"http://localhost:8080/short/3QkkP\"", text);
        Assert.Contains("href=\"http://localhost:8080/short/3QkkP\"", text);
    }

    [Fact]
    public async Task Second_create_still_says_ready()
    {
        using var client = factory.CreateClient();
        var first = await (await client.PostAsync("/", Form(LongUrl, ""))).Content.ReadAsStringAsync();
        var second = await (await client.PostAsync("/", Form(LongUrl, ""))).Content.ReadAsStringAsync();

        Assert.Contains("Short link ready", first);
        Assert.Contains("Short link ready", second);
    }

    [Fact]
    public async Task Api_400_keeps_the_typed_url()
    {
        factory.Handler.Status = HttpStatusCode.BadRequest;
        factory.Handler.Body = """{"status":400,"error":"Bad Request","message":"longUrl must not target this service","shortCode":null}""";
        using var client = factory.CreateClient();
        var text = await (await client.PostAsync("/", Form("http://localhost:8080/self", ""))).Content.ReadAsStringAsync();

        Assert.Contains("longUrl must not target this service", text);
        Assert.Contains("value=\"http://localhost:8080/self\"", text);
        Assert.DoesNotContain("Short link ready", text);
    }

    [Fact]
    public async Task Api_503_shows_the_message()
    {
        factory.Handler.Status = HttpStatusCode.ServiceUnavailable;
        factory.Handler.Body = """{"status":503,"error":"Service Unavailable","message":"The database is unavailable","shortCode":null}""";
        using var client = factory.CreateClient();
        var text = await (await client.PostAsync("/", Form(LongUrl, ""))).Content.ReadAsStringAsync();

        Assert.Contains("The database is unavailable", text);
    }

    [Fact]
    public async Task Http_error_is_a_reachable_sentence()
    {
        factory.Handler.Error = new HttpRequestException("down");
        using var client = factory.CreateClient();
        var text = await (await client.PostAsync("/", Form(LongUrl, ""))).Content.ReadAsStringAsync();
        var error = text.Split("class=\"error\"", 2)[^1];

        Assert.Contains("The link service could not be reached.", text);
        Assert.DoesNotContain("<html", error[..Math.Min(80, error.Length)]);
    }

    [Fact]
    public async Task Html_body_is_not_rendered()
    {
        factory.Handler.Status = HttpStatusCode.NotFound;
        factory.Handler.Media = "text/html";
        factory.Handler.Body = "<html>Whitelabel</html>";
        using var client = factory.CreateClient();
        var text = await (await client.PostAsync("/", Form(LongUrl, ""))).Content.ReadAsStringAsync();

        Assert.Contains("The link service could not be reached.", text);
        Assert.DoesNotContain("Whitelabel", text);
    }

    [Fact]
    public async Task First_paint_uses_the_pictures()
    {
        using var client = factory.CreateClient();
        var text = await (await client.GetAsync("/")).Content.ReadAsStringAsync();

        Assert.Contains("alt=\"Stone table with an open sketchbook, a pencil, and a ceramic cup\"", text);
        Assert.Contains("alt=\"Hands lowering a rolled blue sheet into a ceramic bowl\"", text);
        Assert.Contains("alt=\"Five dotted stones in a row on blue paper\"", text);
        Assert.Contains("alt=\"Open window looking onto a garden path\"", text);
        Assert.DoesNotContain("Short link ready", text);
    }

    [Theory]
    [InlineData("/assets/hero-desk.webp")]
    [InlineData("/assets/step-paste.webp")]
    [InlineData("/assets/step-code.webp")]
    [InlineData("/assets/step-open.webp")]
    [InlineData("/fonts/fraunces.woff2")]
    [InlineData("/fonts/source-sans-3.woff2")]
    [InlineData("/styles.css")]
    [InlineData("/app.js")]
    public async Task Pictures_and_fonts_are_local_files(string path)
    {
        using var client = factory.CreateClient();
        var asset = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, asset.StatusCode);
        Assert.NotEmpty(await asset.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Unknown_client_route_is_a_quiet_page()
    {
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/no-such");
        var text = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Short", text);
        Assert.Contains("href=\"/\"", text);
        Assert.DoesNotContain("<img", text);
        Assert.DoesNotContain("Link not found", text);
    }

    private static FormUrlEncodedContent Form(string longUrl, string ttl) =>
        new(new Dictionary<string, string> { ["longUrl"] = longUrl, ["ttlInDays"] = ttl });
}

public sealed class RecordingHandler : HttpMessageHandler
{
    public List<(string Path, string Body)> Calls { get; } = [];

    public Exception? Error { get; set; }

    public HttpStatusCode Status { get; set; } = HttpStatusCode.Created;

    public string Media { get; set; } = "application/json";

    public string Body { get; set; } = "";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
        Calls.Add((request.RequestUri?.AbsolutePath ?? "", body));
        if (Error is not null)
        {
            throw Error;
        }

        var response = new HttpResponseMessage(Status)
        {
            Content = new StringContent(Body, Encoding.UTF8, Media),
        };
        return response;
    }
}

public sealed class WebFactory : WebApplicationFactory<Program>
{
    public RecordingHandler Handler { get; } = new();

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        host.Services.GetRequiredService<ApiHandlerHolder>().Handler = Handler;
        return host;
    }
}
