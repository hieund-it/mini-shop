using System.Runtime.InteropServices;

namespace MiniShop.Setup.Checkers;

/// <summary>
/// Checks .NET SDK version and environment requirements
/// </summary>
public class EnvironmentChecker : BaseSetupChecker
{
    public override string Name => "🔧 .NET Environment";

    public override async Task<CheckResult> CheckAsync()
    {
        try
        {
            // Check .NET Version
            var runtimeVersion = RuntimeInformation.FrameworkDescription;
            var minDotNetVersion = 8;
            
            if (!runtimeVersion.Contains($".NET {minDotNetVersion}") && !runtimeVersion.Contains(".NET 9") && !runtimeVersion.Contains(".NET 10"))
            {
                return Failure(
                    $"❌ .NET 8.0+ required",
                    $"Current: {runtimeVersion}"
                );
            }

            // Check OS
            var osDescription = RuntimeInformation.OSDescription;
            if (string.IsNullOrWhiteSpace(osDescription))
            {
                return Failure("Unable to detect OS");
            }

            // Check .NET CLI and get SDK version
            var (dotnetPath, sdkVersion) = await GetDotnetPathAndVersionAsync();
            if (string.IsNullOrEmpty(dotnetPath))
            {
                return Failure("❌ dotnet CLI not found in PATH", "Please ensure .NET SDK is installed and added to system PATH");
            }

            // Get architecture
            var architecture = RuntimeInformation.ProcessArchitecture.ToString();

            // Store environment info globally
            EnvironmentInfo.Runtime = runtimeVersion;
            EnvironmentInfo.OS = osDescription;
            EnvironmentInfo.DotnetCLI = dotnetPath;
            EnvironmentInfo.SDKVersion = sdkVersion;
            EnvironmentInfo.Architecture = architecture;

            var details = $"Runtime: {runtimeVersion}\nSDK: {sdkVersion}\nOS: {osDescription}\nArchitecture: {architecture}\n.NET CLI: {dotnetPath}";
            return Success("✅ .NET environment is correctly configured", details);
        }
        catch (Exception ex)
        {
            return Failure("❌ Error checking environment", ex.Message);
        }
    }

    private async Task<(string path, string version)> GetDotnetPathAndVersionAsync()
    {
        try
        {
            var startInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = "--version",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };

            using (var process = System.Diagnostics.Process.Start(startInfo))
            {
                if (process == null) return (string.Empty, string.Empty);
                
                var output = await process.StandardOutput.ReadToEndAsync();
                await process.WaitForExitAsync();
                
                if (process.ExitCode == 0)
                {
                    var version = output.Trim();
                    return ("Found", version);
                }
            }
        }
        catch
        {
            // Ignored
        }
        
        return (string.Empty, string.Empty);
    }

    protected override CheckType GetCheckType() => CheckType.Environment;
}

/// <summary>
/// Global environment information storage
/// </summary>
public static class EnvironmentInfo
{
    public static string Runtime { get; set; } = "Unknown";
    public static string OS { get; set; } = "Unknown";
    public static string DotnetCLI { get; set; } = "Unknown";
    public static string SDKVersion { get; set; } = "Unknown";
    public static string Architecture { get; set; } = "Unknown";
    public static string DatabaseVersion { get; set; } = "Unknown";

    public static string GetSummary()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Environment Configuration:");
        sb.AppendLine($"  Runtime: {Runtime}");
        sb.AppendLine($"  .NET SDK: {SDKVersion}");
        sb.AppendLine($"  Architecture: {Architecture}");
        sb.AppendLine($"  OS: {OS}");
        sb.AppendLine($"  Database: {DatabaseVersion}");
        return sb.ToString();
    }
}
