using Microsoft.Extensions.Configuration;
using UrlShortener.Api;
using UrlShortener.Api.Data;
using UrlShortener.Api.Encoding;

namespace UrlShortener.Api.Tests;

public class AppSettingsTests
{
    [Fact]
    public void Dev_defaults_use_the_lab_database()
    {
        var settings = AppSettings.Load(Config([]));

        Assert.Equal("dev", settings.EnvironmentName);
        Assert.Equal("http://localhost:8080", settings.BaseUrl);
        Assert.Equal("shortener_dev", settings.DbName);
        Assert.Equal(3306, settings.DbPort);
        Assert.Equal("root", settings.DbUser);
        Assert.Equal("Tiger", settings.DbPassword);
        Assert.Contains("SslMode=None", settings.ConnectionString());
        Assert.True(settings.DocsEnabled);
    }

    [Fact]
    public void Prod_defaults_prefer_tls_and_the_prod_database()
    {
        var settings = AppSettings.Load(Config(new Dictionary<string, string?>
        {
            ["APP_ENV"] = "prod",
            ["APP_BASE_URL"] = "http://localhost:8080/",
            ["DB_PORT"] = "3307",
            ["DB_HOST"] = "mysql",
        }));

        Assert.True(settings.IsProd);
        Assert.Equal("http://localhost:8080", settings.BaseUrl);
        Assert.Equal("shortener_prod", settings.DbName);
        Assert.Equal(3307, settings.DbPort);
        Assert.Equal("mysql", settings.DbHost);
        Assert.Contains("SslMode=Preferred", settings.ServerConnectionString());
        Assert.False(settings.DocsEnabled);
    }

    [Fact]
    public void Explicit_database_name_is_kept()
    {
        var settings = AppSettings.Load(Config(new Dictionary<string, string?> { ["DB_NAME"] = "custom" }));

        Assert.Equal("custom", settings.DbName);
    }

    [Fact]
    public void Prod_docs_turn_on_only_when_the_flag_says_so()
    {
        var settings = AppSettings.Load(Config(new Dictionary<string, string?>
        {
            ["APP_ENV"] = "prod",
            ["DOCS_ENABLED"] = "true",
        }));

        Assert.True(settings.DocsEnabled);
    }

    [Fact]
    public void Schema_script_splits_into_database_and_table()
    {
        var statements = DatabaseBootstrap.SplitStatements(File.ReadAllText(FindSchema()));

        Assert.Contains(statements, statement => statement.Contains("DATABASE", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(statements, statement => statement.Contains("TABLE", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Prod_refuses_a_table_missing_a_column()
    {
        var present = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "id", "long_url", "short_code", "created_at" };

        var exception = Assert.Throws<InvalidOperationException>(() => DatabaseBootstrap.EnsureColumns(present));

        Assert.Contains("url_mappings", exception.Message);
    }

    [Fact]
    public void Prod_accepts_the_designed_columns()
    {
        var present = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "id", "long_url", "short_code", "created_at", "expires_at" };

        DatabaseBootstrap.EnsureColumns(present);
    }

    [Fact]
    public void Encode_rejects_a_negative_id()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Base62.Encode(-1));
    }

    [Fact]
    public void Decode_rejects_an_empty_or_invalid_code()
    {
        Assert.Throws<ArgumentException>(() => Base62.Decode(""));
        Assert.Throws<ArgumentException>(() => Base62.Decode("+"));
    }

    private static IConfiguration Config(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    private static string FindSchema()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "UrlShortener.Api", "Data", "schema.sql");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("schema.sql");
    }
}
