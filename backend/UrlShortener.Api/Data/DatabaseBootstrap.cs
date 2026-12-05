using MySqlConnector;

namespace UrlShortener.Api.Data;

public static class DatabaseBootstrap
{
    private static readonly string[] RequiredColumns = ["id", "long_url", "short_code", "created_at", "expires_at"];

    public static IReadOnlyList<string> SplitStatements(string script)
    {
        return script.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(statement => statement.Contains("CREATE", StringComparison.OrdinalIgnoreCase))
            .ToArray();
    }

    public static async Task ApplyDevSchemaAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        var script = await File.ReadAllTextAsync(SchemaPath(), cancellationToken);
        var statements = SplitStatements(script);
        var createDatabase = statements.First(statement => statement.Contains("DATABASE", StringComparison.OrdinalIgnoreCase));
        var createTable = statements.First(statement => statement.Contains("TABLE", StringComparison.OrdinalIgnoreCase));

        await ExecuteAsync(settings.ServerConnectionString(), createDatabase, cancellationToken);
        await ExecuteAsync(settings.ConnectionString(), createTable, cancellationToken);
    }

    public static async Task VerifyProdAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        await using var connection = new MySqlConnection(settings.ConnectionString());
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COLUMN_NAME
            FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = @schema AND TABLE_NAME = 'url_mappings'
            """;
        command.Parameters.AddWithValue("@schema", settings.DbName);

        var present = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            present.Add(reader.GetString(0));
        }

        EnsureColumns(present);
    }

    public static void EnsureColumns(IReadOnlySet<string> present)
    {
        if (RequiredColumns.Any(column => !present.Contains(column)))
        {
            throw new InvalidOperationException("url_mappings is missing the columns required by SYSTEM_DESIGN.md");
        }
    }

    private static async Task ExecuteAsync(string connectionString, string sql, CancellationToken cancellationToken)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (MySqlException exception) when (exception.Number is 1007 or 1050)
        {
        }
    }

    private static string SchemaPath()
    {
        return Path.Combine(AppContext.BaseDirectory, "Data", "schema.sql");
    }
}
