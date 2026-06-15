using Dapper;
using Microsoft.Extensions.Configuration;
using Npgsql;

Console.WriteLine($"Running as user {Environment.UserName}");

var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .AddEnvironmentVariables()
    .Build();

var connectionString = config.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException("Connection string 'Postgres' is not configured.");

Console.WriteLine("Connecting to PostgreSQL...");

await using var connection = new NpgsqlConnection(connectionString);
await connection.OpenAsync();

// Create table if it does not exist
await connection.ExecuteAsync("""
    CREATE TABLE IF NOT EXISTS demo_items (
        id         SERIAL PRIMARY KEY,
        message    TEXT        NOT NULL,
        created_at TIMESTAMPTZ NOT NULL DEFAULT now()
    )
    """);

Console.WriteLine("Table 'demo_items' is ready.");

// Insert demo data only when the table is empty
var rowCount = await connection.ExecuteScalarAsync<long>("SELECT COUNT(*) FROM demo_items");

if (rowCount == 0)
{
    await connection.ExecuteAsync(
        "INSERT INTO demo_items (message) VALUES (@Message)",
        new { Message = "Hello from .NET 10 + PostgreSQL!" });

    Console.WriteLine("Demo row inserted.");
}
else
{
    Console.WriteLine($"Table already contains {rowCount} row(s). Skipping insert.");
}

// Read and print all rows
var items = await connection.QueryAsync<DemoItem>(
    "SELECT id, message, created_at AS CreatedAt FROM demo_items ORDER BY id");

Console.WriteLine();
Console.WriteLine("┌────┬──────────────────────────────────────┬─────────────────────────────┐");
Console.WriteLine("│ ID │ Message                              │ Created At                  │");
Console.WriteLine("├────┼──────────────────────────────────────┼─────────────────────────────┤");

foreach (var item in items)
{
    var createdAt = item.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss zzz");
    Console.WriteLine($"│ {item.Id,-2} │ {item.Message,-36} │ {createdAt,-27} │");
}

Console.WriteLine("└────┴──────────────────────────────────────┴─────────────────────────────┘");
Console.WriteLine();
Console.WriteLine("Done.");

record DemoItem(int Id, string Message, DateTime CreatedAt);
