using Microsoft.Extensions.Configuration;

namespace MiniShop.Infrastructure.Setup;

/// <summary>
/// Extension methods for setup validation
/// </summary>
public static class SetupExtensions
{
    /// <summary>
    /// Validates MiniShop environment before starting the application
    /// </summary>
    public static void ValidateEnvironment(this IConfiguration configuration)
    {
        try
        {
            // Try to run setup validation
            var setupExePath = Path.Combine(
                AppContext.BaseDirectory,
                "MiniShop.Setup.exe"
            );

            // On non-Windows, try .dll
            if (!File.Exists(setupExePath))
            {
                setupExePath = Path.Combine(
                    AppContext.BaseDirectory,
                    "MiniShop.Setup.dll"
                );
            }

            // Try alternative path (during development)
            if (!File.Exists(setupExePath))
            {
                var setupDll = Path.Combine(
                    AppContext.BaseDirectory,
                    "..", "..", "..", "MiniShop.Setup", "bin", "Debug", "net8.0", "MiniShop.Setup.dll"
                );
                if (File.Exists(setupDll))
                {
                    setupExePath = setupDll;
                }
            }

            if (File.Exists(setupExePath))
            {
                var startInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "dotnet",
                    Arguments = $"\"{setupExePath}\"",
                    UseShellExecute = true,
                    CreateNoWindow = false
                };

                var process = System.Diagnostics.Process.Start(startInfo);
                if (process != null)
                {
                    process.WaitForExit();
                    
                    if (process.ExitCode != 0)
                    {
                        Console.WriteLine("Setup validation failed. Please fix the issues before running the application.");
                        Environment.Exit(1);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            // Log but don't fail - setup validation is optional
            Console.WriteLine($"Setup validation warning: {ex.Message}");
        }
    }
}
