using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace MiniShop.Setup.Checkers;

/// <summary>
/// Checks application configuration files and settings
/// </summary>
public class ConfigurationChecker : BaseSetupChecker
{
    private readonly string _configPath;
    private readonly IConfiguration _configuration;

    public override string Name => "⚙️ Configuration";

    public ConfigurationChecker(string configPath, IConfiguration configuration)
    {
        _configPath = configPath;
        _configuration = configuration;
    }

    public override async Task<CheckResult> CheckAsync()
    {
        return await Task.Run(() =>
        {
            try
            {
                var issues = new List<string>();

                // Check if appsettings.json exists
                var appSettingsPath = Path.Combine(_configPath, "appsettings.json");
                if (!File.Exists(appSettingsPath))
                {
                    return Failure("❌ appsettings.json not found", $"Expected path: {appSettingsPath}");
                }

                // Check JWT configuration
                var jwtSecret = _configuration["Jwt:Secret"];
                var jwtIssuer = _configuration["Jwt:Issuer"];
                var jwtAudience = _configuration["Jwt:Audience"];

                // Safety check: ensure appsettings.Production.json does NOT contain the JWT secret
                var prodAppSettingsPath = Path.Combine(_configPath, "appsettings.Production.json");
                if (File.Exists(prodAppSettingsPath))
                {
                    try
                    {
                        var prodJson = JsonDocument.Parse(File.ReadAllText(prodAppSettingsPath));
                        if (prodJson.RootElement.TryGetProperty("Jwt", out var jwtElement))
                        {
                            if (jwtElement.TryGetProperty("Secret", out var secretElement))
                            {
                                var secretValue = secretElement.GetString();
                                if (!string.IsNullOrWhiteSpace(secretValue))
                                {
                                    issues.Add("appsettings.Production.json contains Jwt:Secret — remove it and use a secret store (Key Vault / environment variable)");
                                }
                            }
                        }
                    }
                    catch (JsonException jsonEx)
                    {
                        issues.Add($"appsettings.Production.json is malformed: {jsonEx.Message}");
                    }
                    catch (Exception ex)
                    {
                        issues.Add($"Cannot read appsettings.Production.json: {ex.Message}");
                    }
                }

                if (string.IsNullOrWhiteSpace(jwtSecret) || string.IsNullOrWhiteSpace(jwtIssuer) || string.IsNullOrWhiteSpace(jwtAudience))
                {
                    issues.Add("JWT configuration is incomplete");
                }

                // Check Connection String
                var connectionString = _configuration["ConnectionStrings:DefaultConnection"];
                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    issues.Add("Database connection string is missing");
                }

                if (issues.Count > 0)
                {
                    return Failure("❌ Configuration issues found", string.Join("\n", issues));
                }

                var details = $"Config file: {appSettingsPath}\nConnection String: {(string.IsNullOrWhiteSpace(connectionString) ? "Not found" : "Configured")}";
                return Success("✅ Configuration is properly set up", details);
            }
            catch (Exception ex)
            {
                return Failure("❌ Error checking configuration", ex.Message);
            }
        });
    }

    protected override CheckType GetCheckType() => CheckType.Configuration;
}
