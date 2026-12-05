using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using UrlShortener.Api.Data;
using UrlShortener.Api.Models;

namespace UrlShortener.Api.Tests.Web;

public class UrlShortenerApiTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory factory;

    public UrlShortenerApiTests(ApiFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task Valid_url_returns_201_and_a_short_code()
    {
        var body = await PostAsync("https://example.com/api-design/first");

        Assert.Equal(HttpStatusCode.Created, body.Status);
        Assert.StartsWith("http://localhost:8080/short/", body.ShortUrl);
        Assert.InRange(body.ShortCode.Length, 5, 7);
        Assert.False(string.IsNullOrWhiteSpace(body.ExpiresAt));
    }

    [Fact]
    public async Task Second_post_of_the_same_url_reuses_the_code()
    {
        const string url = "https://example.com/api-design/same";
        var first = await PostAsync(url);
        var second = await PostAsync(url);

        Assert.Equal(first.ShortCode, second.ShortCode);
    }

    [Fact]
    public async Task Invalid_url_returns_400_json()
    {
        using var client = Client();
        var response = await client.PostAsJsonAsync("/api/v1/shorten", new { longUrl = "not-a-valid-url" });
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(400, json.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("message").GetString()));
    }

    [Fact]
    public async Task Malformed_json_returns_400()
    {
        using var client = Client();
        using var content = new StringContent("{", System.Text.Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/api/v1/shorten", content);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(400, json.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task Self_loop_returns_400()
    {
        using var client = Client();
        var response = await client.PostAsJsonAsync("/api/v1/shorten", new { longUrl = "http://localhost:8080/self" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Active_code_redirects_302_to_the_long_url()
    {
        const string url = "https://example.com/api-design/redirect";
        var created = await PostAsync(url);
        using var client = Client();
        var response = await client.GetAsync("/short/" + created.ShortCode);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(url, response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Unknown_code_returns_friendly_html()
    {
        using var client = Client();
        var response = await client.GetAsync("/short/unknown");
        var text = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("Link not found", text);
        Assert.DoesNotContain("Whitelabel", text);
        Assert.DoesNotContain("\"detail\"", text);
    }

    [Fact]
    public async Task Expired_code_returns_friendly_html()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<UrlShortenerDbContext>();
        db.UrlMappings.Add(new UrlMapping
        {
            LongUrl = "https://example.com/api-design/expired",
            ShortCode = "expired1",
            CreatedAt = DateTime.UtcNow.AddDays(-10),
            ExpiresAt = DateTime.UtcNow.AddMinutes(-5),
        });
        await db.SaveChangesAsync();

        using var client = Client();
        var response = await client.GetAsync("/short/expired1");
        var text = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("<h1>Link not found</h1>", text);
    }

    private HttpClient Client() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private async Task<CreatedBody> PostAsync(string longUrl)
    {
        using var client = Client();
        var response = await client.PostAsJsonAsync("/api/v1/shorten", new { longUrl });
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        return new CreatedBody(
            response.StatusCode,
            json.GetProperty("shortUrl").GetString() ?? "",
            json.GetProperty("shortCode").GetString() ?? "",
            json.GetProperty("expiresAt").GetString() ?? "");
    }

    private sealed record CreatedBody(HttpStatusCode Status, string ShortUrl, string ShortCode, string ExpiresAt);
}

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection connection = new("Data Source=UrlShortenerTests;Mode=Memory;Cache=Shared");

    public ApiFactory()
    {
        Environment.SetEnvironmentVariable("APP_ENV", "test");
        Environment.SetEnvironmentVariable("APP_BASE_URL", "http://localhost:8080");
        connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("APP_ENV", "test");
        builder.UseSetting("APP_BASE_URL", "http://localhost:8080");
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
