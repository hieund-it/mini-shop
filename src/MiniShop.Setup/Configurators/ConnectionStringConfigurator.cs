using Microsoft.Extensions.Configuration;
using MiniShop.Setup.Models;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MiniShop.Setup.Configurators;

/// <summary>
/// Ensures the database connection string is configured.
/// If missing, prompts the user (the only interactive step in the auto-setup wizard)
/// and writes the result to <c>appsettings.Development.json</c>.
/// </summary>
public class ConnectionStringConfigurator
{
    private const string DefaultConnectionString =
        "Server=localhost;Database=MiniShopDb;Trusted_Connection=true;TrustServerCertificate=true;";

    private readonly IConfiguration _configuration;
    private readonly string _presentationProjectPath;

    public ConnectionStringConfigurator(IConfiguration configuration, string presentationProjectPath)
    {
        _configuration = configuration;
        _presentationProjectPath = presentationProjectPath;
    }

    /// <summary>
    /// Returns success with the connection string value (existing or newly entered).
    /// Value property contains the string for config rebuild.
    /// </summary>
    public async Task<ConfiguratorResult> EnsureConfiguredAsync()
    {
        try
        {
            var existing = _configuration["ConnectionStrings:DefaultConnection"];
            if (!string.IsNullOrWhiteSpace(existing))
                return new ConfiguratorResult(true, "Connection string already configured", Value: existing);

            // Only interactive step — prompt user
            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[yellow]  No database connection string found.[/]");

            var connStr = AnsiConsole.Prompt(
                new TextPrompt<string>("  [bold]Enter SQL Server connection string:[/]")
                    .DefaultValue(DefaultConnectionString)
                    .AllowEmpty());

            if (string.IsNullOrWhiteSpace(connStr))
                connStr = DefaultConnectionString;

            await WriteConnectionStringAsync(connStr);

            return new ConfiguratorResult(true, "Connection string saved to appsettings.Development.json",
                Value: connStr);
        }
        catch (Exception ex)
        {
            return new ConfiguratorResult(false, "Failed to configure connection string", ex.Message);
        }
    }

    private async Task WriteConnectionStringAsync(string connectionString)
    {
        var filePath = Path.Combine(_presentationProjectPath, "appsettings.Development.json");
        JsonNode root;

        if (File.Exists(filePath))
        {
            try
            {
                var existingJson = await File.ReadAllTextAsync(filePath);
                root = JsonNode.Parse(existingJson) ?? new JsonObject();
                // Ensure root is an object — if it's an array or scalar, start fresh
                if (root is not JsonObject)
                    root = new JsonObject();
            }
            catch
            {
                // Corrupt JSON — overwrite with fresh structure
                root = new JsonObject();
            }
        }
        else
        {
            root = new JsonObject();
        }

        var rootObj = (JsonObject)root;

        // Ensure ConnectionStrings section is a valid object
        if (!rootObj.ContainsKey("ConnectionStrings") || rootObj["ConnectionStrings"] is not JsonObject)
            rootObj["ConnectionStrings"] = new JsonObject();

        rootObj["ConnectionStrings"]!.AsObject()["DefaultConnection"] = connectionString;

        var options = new JsonSerializerOptions { WriteIndented = true };
        await File.WriteAllTextAsync(filePath, root.ToJsonString(options));
    }
}
