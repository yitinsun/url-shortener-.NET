namespace UrlShortener.Api;

public sealed record AppSettings(
    string EnvironmentName,
    string BaseUrl,
    string DbHost,
    int DbPort,
    string DbName,
    string DbUser,
    string DbPassword,
    bool DocsEnabled)
{
    public bool IsProd => string.Equals(EnvironmentName, "prod", StringComparison.OrdinalIgnoreCase);

    public bool IsTest => string.Equals(EnvironmentName, "test", StringComparison.OrdinalIgnoreCase);

    public static AppSettings Load(IConfiguration configuration)
    {
        var environmentName = configuration["APP_ENV"];
        if (string.IsNullOrWhiteSpace(environmentName))
        {
            environmentName = "dev";
        }

        var baseUrl = configuration["APP_BASE_URL"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            baseUrl = "http://localhost:8080";
        }

        var dbName = configuration["DB_NAME"];
        if (string.IsNullOrWhiteSpace(dbName))
        {
            dbName = string.Equals(environmentName, "prod", StringComparison.OrdinalIgnoreCase)
                ? "shortener_prod"
                : "shortener_dev";
        }

        var port = 3306;
        var portText = configuration["DB_PORT"];
        if (!string.IsNullOrWhiteSpace(portText) && int.TryParse(portText, out var parsed))
        {
            port = parsed;
        }

        return new AppSettings(
            environmentName,
            baseUrl.TrimEnd('/'),
            configuration["DB_HOST"] is { Length: > 0 } host ? host : "localhost",
            port,
            dbName,
            configuration["DB_USER"] is { Length: > 0 } user ? user : "root",
            configuration["DB_PASSWORD"] ?? "Tiger",
            ReadDocsEnabled(configuration, environmentName));
    }

    private static bool ReadDocsEnabled(IConfiguration configuration, string environmentName)
    {
        var flag = configuration["DOCS_ENABLED"];
        if (string.IsNullOrWhiteSpace(flag))
        {
            return !string.Equals(environmentName, "prod", StringComparison.OrdinalIgnoreCase);
        }

        return flag.Equals("true", StringComparison.OrdinalIgnoreCase) || flag == "1";
    }

    public string ConnectionString()
    {
        return $"Server={DbHost};Port={DbPort};Database={DbName};User ID={DbUser};Password={DbPassword};SslMode={SslMode()};CharSet=utf8mb4";
    }

    public string ServerConnectionString()
    {
        return $"Server={DbHost};Port={DbPort};User ID={DbUser};Password={DbPassword};SslMode={SslMode()};CharSet=utf8mb4";
    }

    private string SslMode() => IsProd ? "Preferred" : "None";
}
