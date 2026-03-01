using Microsoft.Extensions.Configuration;
using MiniShop.Setup.Models;
using System.Diagnostics;
using System.Security.Cryptography;

namespace MiniShop.Setup.Configurators;

/// <summary>
/// Ensures JWT secret is configured.
/// If missing, generates a cryptographically secure secret and persists it
/// via <c>dotnet user-secrets</c> on the MiniShop.Presentation project.
/// </summary>
public class JwtSecretConfigurator
{
    private readonly IConfiguration _configuration;
    private readonly string _presentationProjectPath;

    public JwtSecretConfigurator(IConfiguration configuration, string presentationProjectPath)
    {
        _configuration = configuration;
        _presentationProjectPath = presentationProjectPath;
    }

    /// <summary>
    /// Returns success with the secret value (existing or newly generated).
    /// Value property contains the secret for config rebuild.
    /// </summary>
    public async Task<ConfiguratorResult> EnsureSecretAsync()
    {
        try
        {
            var existing = _configuration["Jwt:Secret"];
            if (!string.IsNullOrWhiteSpace(existing))
                return new ConfiguratorResult(true, "JWT secret already configured", Value: existing);

            var secret = GenerateSecret();
            var success = await SetUserSecretAsync("Jwt:Secret", secret);

            if (!success)
                return new ConfiguratorResult(false, "Failed to save JWT secret",
                    "Ensure .NET SDK is installed and dotnet CLI is in PATH");

            var preview = secret.Length > 8 ? secret[..8] + "..." : "***";
            return new ConfiguratorResult(true, "JWT secret generated and saved to user-secrets",
                $"Secret preview: {preview}", Value: secret);
        }
        catch (Exception ex)
        {
            return new ConfiguratorResult(false, "JWT secret configuration failed", ex.Message);
        }
    }

    // 48 bytes → 64 base64 chars (well above 32-char minimum required by MiniShop)
    private static string GenerateSecret()
    {
        var bytes = RandomNumberGenerator.GetBytes(48);
        return Convert.ToBase64String(bytes);
    }

    private async Task<bool> SetUserSecretAsync(string key, string value)
    {
        var csprojPath = Path.Combine(_presentationProjectPath, "MiniShop.Presentation.csproj");
        if (!File.Exists(csprojPath))
            return false;

        // Initialize user-secrets store (idempotent — safe if already initialized)
        await RunProcessAsync("dotnet", $"user-secrets init --project \"{csprojPath}\"");

        // Persist the secret
        var exitCode = await RunProcessAsync("dotnet",
            $"user-secrets set \"{key}\" \"{value}\" --project \"{csprojPath}\"");
        return exitCode == 0;
    }

    private static async Task<int> RunProcessAsync(string fileName, string arguments)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using var process = Process.Start(startInfo);
        if (process == null) return -1;

        await process.WaitForExitAsync();
        return process.ExitCode;
    }
}
