using UrlShortener.Api.Models;
using UrlShortener.Api.Repositories;
using UrlShortener.Api.Services;

namespace UrlShortener.Api.Tests.Services;

public class UrlShortenerServiceTests
{
    private static readonly DateTime Now = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Missing_short_code_throws()
    {
        var service = Service(new FakeRepository());

        await Assert.ThrowsAsync<ResourceNotFoundException>(() => service.ResolveAsync("missing", CancellationToken.None));
    }

    [Fact]
    public async Task Expired_mapping_throws()
    {
        var repository = new FakeRepository
        {
            ByCode = new UrlMapping { ShortCode = "old", LongUrl = "https://example.com/old", ExpiresAt = Now.AddMinutes(-1) },
        };

        await Assert.ThrowsAsync<ResourceNotFoundException>(() => Service(repository).ResolveAsync("old", CancellationToken.None));
    }

    [Fact]
    public async Task Active_long_url_is_returned_without_a_second_insert()
    {
        var existing = new UrlMapping { ShortCode = "same", LongUrl = "https://example.com/docs", ExpiresAt = Now.AddDays(10) };
        var repository = new FakeRepository { Active = existing };

        var row = await Service(repository).CreateAsync("https://example.com/docs", 15, CancellationToken.None);

        Assert.Same(existing, row);
        Assert.Equal(0, repository.Inserts);
    }

    [Fact]
    public async Task Omitted_ttl_is_730_days()
    {
        var repository = new FakeRepository();

        await Service(repository).CreateAsync("https://example.com/docs", null, CancellationToken.None);

        Assert.Equal(Now.AddDays(730), repository.InsertedExpiry);
    }

    [Fact]
    public async Task Self_loop_is_rejected()
    {
        var exception = await Assert.ThrowsAsync<UrlValidationException>(() =>
            Service(new FakeRepository()).CreateAsync("http://localhost:8080/loop", null, CancellationToken.None));

        Assert.Contains("this service", exception.Message);
    }

    [Fact]
    public async Task Missing_url_and_bad_ttl_are_rejected()
    {
        await Assert.ThrowsAsync<UrlValidationException>(() =>
            Service(new FakeRepository()).CreateAsync(null, null, CancellationToken.None));
        await Assert.ThrowsAsync<UrlValidationException>(() =>
            Service(new FakeRepository()).CreateAsync("javascript:alert(1)", null, CancellationToken.None));
        await Assert.ThrowsAsync<UrlValidationException>(() =>
            Service(new FakeRepository()).CreateAsync("https://example.com/docs", 0, CancellationToken.None));
    }

    [Fact]
    public async Task Oversize_url_is_rejected()
    {
        var url = "https://example.com/" + new string('a', 2040);

        await Assert.ThrowsAsync<UrlValidationException>(() =>
            Service(new FakeRepository()).CreateAsync(url, null, CancellationToken.None));
    }

    private static UrlShortenerService Service(FakeRepository repository)
    {
        var settings = new AppSettings("test", "http://localhost:8080", "localhost", 3306, "shortener_dev", "root", "Tiger", true);
        return new UrlShortenerService(repository, settings, new FixedClock(Now));
    }

    private sealed class FixedClock(DateTime utc) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utc, TimeSpan.Zero);
    }

    private sealed class FakeRepository : IUrlMappingRepository
    {
        public UrlMapping? ByCode { get; init; }

        public UrlMapping? Active { get; init; }

        public int Inserts { get; private set; }

        public DateTime InsertedExpiry { get; private set; }

        public Task<UrlMapping?> FindByShortCodeAsync(string shortCode, CancellationToken cancellationToken) =>
            Task.FromResult(ByCode);

        public Task<UrlMapping?> FindActiveByLongUrlAsync(string longUrl, DateTime now, CancellationToken cancellationToken) =>
            Task.FromResult(Active);

        public Task<UrlMapping> InsertAsync(string longUrl, DateTime expiresAt, CancellationToken cancellationToken)
        {
            Inserts++;
            InsertedExpiry = expiresAt;
            return Task.FromResult(new UrlMapping { LongUrl = longUrl, ShortCode = "new", ExpiresAt = expiresAt });
        }
    }
}
