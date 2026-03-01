using System.Diagnostics;

namespace MiniShop.Setup.Helpers;

/// <summary>
/// Launches the MiniShop.Presentation application via <c>dotnet run</c>.
/// </summary>
public static class AppLauncher
{
    public static async Task<int> LaunchMiniShopAsync(string projectPath)
    {
        AnsiConsole.MarkupLine("[bold green]✨ Environment ready![/]");
        AnsiConsole.MarkupLine("[bold yellow]🚀 Launching MiniShop...[/]");
        AnsiConsole.WriteLine();

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = "run",
                WorkingDirectory = projectPath,
                UseShellExecute = false,
                CreateNoWindow = false
            };

            using var process = Process.Start(startInfo);
            if (process != null)
            {
                await process.WaitForExitAsync();
                return process.ExitCode;
            }

            AnsiConsole.MarkupLine("[red]  Failed to start dotnet process[/]");
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]  ❌ Launch failed: {ex.Message}[/]");
            AnsiConsole.MarkupLine($"  [dim]Manual: cd \"{projectPath}\" && dotnet run[/]");
        }

        return 1;
    }
}
