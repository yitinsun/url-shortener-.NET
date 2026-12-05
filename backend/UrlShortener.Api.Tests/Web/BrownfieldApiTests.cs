using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using UrlShortener.Api.Data;
using UrlShortener.Api.Web;

namespace UrlShortener.Api.Tests.Web;

public class LegalPathTests : IClassFixture<DocsOnFactory>
{
    private readonly DocsOnFactory factory;

    public LegalPathTests(DocsOnFactory factory) => this.factory = factory;

    [Fact]
    public void Not_found_page_escapes_markup()
    {
        var page = StatusPages.NotFound("/a<b>&\"c");

        Assert.Contains("&lt;", page);
        Assert.Contains("&amp;", page);
        Assert.Contains("&quot;", page);
        Assert.DoesNotContain("<b>", page);
    }

    [Fact]
    public async Task Active_code_still_redirects()
    {
        using var client = Client();
        var created = await client.PostAsJsonAsync("/api/v1/shorten", new { longUrl = "https://example.com/legal" });
        var code = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("shortCode").GetString();

        var response = await client.GetAsync($"/short/{code}");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Equal("https://example.com/legal", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Unknown_code_is_friendly_html()
    {
        using var client = Client();
        await AssertFriendly404(await client.GetAsync("/short/unknown"), "/short/unknown");
    }

    [Theory]
    [InlineData("/b9K2x1")]
    [InlineData("/")]
    [InlineData("/nope")]
    [InlineData("/index.html")]
    [InlineData("/short/")]
    [InlineData("/metrics")]
    [InlineData("/api/v1/shorten")]
    public async Task Illegal_paths_are_friendly_html(string path)
    {
        using var client = Client();
        await AssertFriendly404(await client.GetAsync(path), path);
    }

    [Fact]
    public async Task Valid_post_stays_json()
    {
        using var client = Client();
        var response = await client.PostAsJsonAsync("/api/v1/shorten", new { longUrl = "https://example.com/still-json" });
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("shortCode").GetString()));
    }

    [Fact]
    public async Task Openapi_lists_create_and_omits_the_redirect()
    {
        using var client = Client();
        var response = await client.GetAsync("/openapi.json");
        var text = await response.Content.ReadAsStringAsync();
        var json = JsonDocument.Parse(text).RootElement;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("URL Shortener API", json.GetProperty("info").GetProperty("title").GetString());
        Assert.Equal("0.1.0", json.GetProperty("info").GetProperty("version").GetString());
        Assert.Equal("http://localhost:8080", json.GetProperty("servers")[0].GetProperty("url").GetString());
        Assert.Contains("/api/v1/shorten", text);
        Assert.DoesNotContain("/{shortCode}", text);
        Assert.True(json.GetProperty("paths").TryGetProperty("/api/v1/shorten", out var create));
        var responses = create.GetProperty("post").GetProperty("responses");
        Assert.True(responses.TryGetProperty("201", out _));
        Assert.True(responses.TryGetProperty("400", out _));
        Assert.True(responses.TryGetProperty("503", out _));
        Assert.False(json.TryGetProperty("security", out _));
    }

    [Fact]
    public async Task Docs_page_names_the_api()
    {
        using var client = Client();
        var response = await client.GetAsync("/docs");
        var text = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("URL Shortener API", text);
        Assert.Contains("0.1.0", text);
    }

    private HttpClient Client() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private static async Task AssertFriendly404(HttpResponseMessage response, string path)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("<h1>Link not found</h1>", text);
        Assert.DoesNotContain("Whitelabel", text);
        Assert.DoesNotContain("\"detail\"", text);
        Assert.Contains(System.Net.WebUtility.HtmlEncode(path), text);
        Assert.Contains("href=\"/api/v1/shorten\"", text);
        Assert.Contains("href=\"/docs\"", text);
        Assert.Contains("href=\"/short/{code}\"", text);
    }
}

public class DocsOffTests : IClassFixture<DocsOffFactory>
{
    private readonly DocsOffFactory factory;

    public DocsOffTests(DocsOffFactory factory) => this.factory = factory;

    [Theory]
    [InlineData("/docs")]
    [InlineData("/openapi.json")]
    public async Task Docs_paths_are_illegal_when_docs_are_off(string path)
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var response = await client.GetAsync(path);
        var text = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("<h1>Link not found</h1>", text);
    }
}

public class HtmlSanitizerTests : IClassFixture<HtmlFactory>
{
    private readonly HtmlFactory factory;

    public HtmlSanitizerTests(HtmlFactory factory) => this.factory = factory;

    [Theory]
    [InlineData("https://example.com/path", false)]
    [InlineData("https://example.com/script", false)]
    [InlineData("", false)]
    [InlineData("<script>alert(1)</script>", true)]
    [InlineData("https://example.com/path?q=<script>alert(1)</script>", true)]
    [InlineData("<img src=x>", true)]
    [InlineData("https://example.com/path?q=<img src=x>", true)]
    [InlineData("<b>hello</b>", true)]
    public void AngleSharp_detects_elements(string? value, bool markedUnsafe)
    {
        Assert.Equal(markedUnsafe, HtmlSanitizer.LooksUnsafe(value));
    }

    [Fact]
    public void Null_value_is_safe()
    {
        Assert.False(HtmlSanitizer.LooksUnsafe(null));
    }

    [Fact]
    public void Project_file_has_the_signed_packages_and_no_auth_library()
    {
        var text = File.ReadAllText(FindProject()).ToLowerInvariant();

        Assert.Contains("swashbuckle.aspnetcore", text);
        Assert.Contains("anglesharp", text);
        foreach (var banned in new[] { "jwtbearer", "microsoft.aspnetcore.authentication", "identitymodel" })
        {
            Assert.DoesNotContain(banned, text);
        }
    }

    [Fact]
    public async Task Html_in_long_url_is_400_json_without_a_token()
    {
        using var client = factory.CreateClient();
        foreach (var longUrl in new[]
        {
            "https://example.com/path?q=<script>alert(1)</script>",
            "https://example.com/path?q=<img src=x>",
            "<b>hello</b>",
        })
        {
            var response = await client.PostAsJsonAsync("/api/v1/shorten", new { longUrl });
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var message = body.GetProperty("message").GetString()!.ToLowerInvariant();

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal(400, body.GetProperty("status").GetInt32());
            Assert.Equal("Bad Request", body.GetProperty("error").GetString());
            Assert.Equal(JsonValueKind.Null, body.GetProperty("shortCode").ValueKind);
            Assert.True(message.Contains("html") || message.Contains("sanitization"));
            Assert.False(response.Headers.Contains("WWW-Authenticate"));
        }
    }

    [Fact]
    public async Task Clean_post_stays_public_and_illegal_paths_stay_html()
    {
        using var client = factory.CreateClient();
        var created = await client.PostAsJsonAsync("/api/v1/shorten", new { longUrl = "https://example.com/path" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var blocked = await client.PostAsJsonAsync("/nope", new { longUrl = "https://example.com/path?q=<script>alert(1)</script>" });
        var blockedText = await blocked.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.NotFound, blocked.StatusCode);
        Assert.Equal("text/html", blocked.Content.Headers.ContentType?.MediaType);
        Assert.Contains("Link not found", blockedText);

        var invalid = await client.PostAsync("/api/v1/shorten", new StringContent("not-json", System.Text.Encoding.UTF8, "application/json"));
        var invalidBody = await invalid.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(JsonValueKind.Null, invalidBody.GetProperty("shortCode").ValueKind);

        var number = await client.PostAsJsonAsync("/api/v1/shorten", new { longUrl = 1 });
        var numberBody = await number.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(HttpStatusCode.BadRequest, number.StatusCode);
        Assert.DoesNotContain("sanitization", numberBody.GetProperty("message").GetString()!.ToLowerInvariant());
    }

    private static string FindProject()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "UrlShortener.Api", "UrlShortener.Api.csproj");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("UrlShortener.Api.csproj");
    }
}

public sealed class DocsOnFactory : SqliteApiFactory
{
    public DocsOnFactory()
        : base("UrlShortenerDocsOn", null)
    {
    }
}

public sealed class HtmlFactory : SqliteApiFactory
{
    public HtmlFactory()
        : base("UrlShortenerHtml", null)
    {
    }
}

public sealed class DocsOffFactory : SqliteApiFactory
{
    public DocsOffFactory()
        : base("UrlShortenerDocsOff", false)
    {
    }
}

public class SqliteApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection connection;
    private readonly bool? docsEnabled;

    public SqliteApiFactory(string databaseName, bool? docsEnabled)
    {
        this.docsEnabled = docsEnabled;
        Environment.SetEnvironmentVariable("APP_ENV", "test");
        Environment.SetEnvironmentVariable("APP_BASE_URL", "http://localhost:8080");
        connection = new SqliteConnection($"Data Source={databaseName};Mode=Memory;Cache=Shared");
        connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("APP_ENV", "test");
        builder.UseSetting("APP_BASE_URL", "http://localhost:8080");
        if (docsEnabled is bool enabled)
        {
            builder.UseSetting("DOCS_ENABLED", enabled ? "true" : "false");
        }

        builder.ConfigureServices(services =>
        {
            services.AddSingleton(connection);
            services.AddDbContext<UrlShortenerDbContext>(options => options.UseSqlite(connection));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UrlShortenerDbContext>();
        db.Database.EnsureCreated();
        db.Database.ExecuteSqlRaw("DELETE FROM sqlite_sequence WHERE name = 'url_mappings'");
        db.Database.ExecuteSqlRaw("INSERT INTO sqlite_sequence (name, seq) VALUES ('url_mappings', 56800234)");
        return host;
    }

    protected override void Dispose(bool disposing)
    {
        connection.Dispose();
        base.Dispose(disposing);
    }
}
