using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MiniShop.Infrastructure.Context;
using MiniShop.Setup.Configurators;
using MiniShop.Setup.Helpers;
using MiniShop.Setup.Models;

namespace MiniShop.Setup;

/// <summary>
/// Orchestrates the full automated first-run setup:
/// env check → connection string → JWT secret → DB init → validate all → launch.
/// </summary>
public class AutoSetupWizard
{
    private readonly ILoggerFactory _loggerFactory;

    public AutoSetupWizard(ILoggerFactory loggerFactory)
    {
        _loggerFactory = loggerFactory;
    }

    public async Task<int> RunAsync()
    {
        AnsiConsole.MarkupLine("[bold cyan]╔═══════════════════════════════════════════════════════════╗[/]");
        AnsiConsole.MarkupLine("[bold cyan]║        🚀 MiniShop Auto Setup Wizard                      ║[/]");
        AnsiConsole.MarkupLine("[bold cyan]╚═══════════════════════════════════════════════════════════╝[/]");
        AnsiConsole.MarkupLine("[dim]Automatically configuring your MiniShop environment...[/]");
        AnsiConsole.WriteLine();

        var projectPath = PathHelper.GetMiniShopPresentationProjectPath();
        if (!Directory.Exists(projectPath))
        {
            AnsiConsole.MarkupLine("[red]❌ Cannot find MiniShop.Presentation project[/]");
            AnsiConsole.MarkupLine($"  [dim]Expected: {projectPath}[/]");
            return 1;
        }

        // Step 1: Environment (fail-fast — must have .NET SDK before anything else)
        if (!await RunStepAsync("1/5  .NET Environment", async () =>
        {
            var result = await new EnvironmentChecker().CheckAsync();
            if (!result.IsSuccess) throw new Exception(result.Details ?? result.Message);
        })) return 1;

        var config = BuildConfiguration(projectPath);

        // Step 2: Connection string — only interactive step (no spinner, may prompt)
        AnsiConsole.MarkupLine("[bold cyan]2/5  Database Connection[/]");
        var connCfg = new ConnectionStringConfigurator(config, projectPath);
        var connResult = await connCfg.EnsureConfiguredAsync();
        PrintResult(connResult.Success, connResult.Message, connResult.Details);
        if (!connResult.Success) return 1;

        // Step 3: JWT secret (auto-generated, non-interactive)
        ConfiguratorResult? jwtResult = null;
        if (!await RunStepAsync("3/5  JWT Secret", async () =>
        {
            var jwtCfg = new JwtSecretConfigurator(config, projectPath);
            jwtResult = await jwtCfg.EnsureSecretAsync();
            if (!jwtResult.Success) throw new Exception(jwtResult.Details ?? jwtResult.Message);
        })) return 1;

        // Rebuild config with newly configured values so checkers see them
        var overrides = BuildOverrides(connResult, jwtResult);
        config = BuildConfiguration(projectPath, overrides);
        var sp = BuildServiceProvider(config);

        // Step 4: Database initialization
        if (!await RunStepAsync("4/5  Database Initialization", async () =>
            await InitializeDatabaseAsync(sp)))
        {
            if (sp is IAsyncDisposable asyncSp) await asyncSp.DisposeAsync();
            return 1;
        }

        // Step 5: Full validation via SetupValidator (has its own progress display)
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine("[bold cyan]5/5  Full Validation[/]");
        AnsiConsole.WriteLine();
        var checkers = new List<ISetupChecker>
        {
            new EnvironmentChecker(),
            new ConfigurationChecker(projectPath, config),
            new DatabaseChecker(config, sp),
            new HealthCheckChecker(sp)
        };
        var report = await new SetupValidator(sp).ValidateAsync(checkers);
        if (sp is IAsyncDisposable asyncSp2) await asyncSp2.DisposeAsync();

        if (!report.AllChecksPassed)
        {
            AnsiConsole.MarkupLine("[bold red]Setup incomplete — fix the failures above and retry.[/]");
            return 1;
        }

        return await AppLauncher.LaunchMiniShopAsync(projectPath);
    }

    // Wraps non-interactive step in Spectre spinner; returns false on failure.
    private static async Task<bool> RunStepAsync(string label, Func<Task> action)
    {
        bool success = false;
        string? errorMsg = null;

        try
        {
            await AnsiConsole.Status()
                .Spinner(Spinner.Known.Dots)
                .StartAsync($"[yellow]{label}...[/]", async _ => await action());
            success = true;
        }
        catch (Exception ex)
        {
            errorMsg = ex.Message;
        }

        PrintResult(success, label, errorMsg);
        return success;
    }

    private static void PrintResult(bool success, string label, string? detail)
    {
        if (success)
            AnsiConsole.MarkupLine($"[green]  ✓ {label}[/]");
        else
        {
            AnsiConsole.MarkupLine($"[red]  ✗ {label}[/]");
            if (!string.IsNullOrEmpty(detail))
                AnsiConsole.MarkupLine($"    [dim]{detail}[/]");
        }
    }

    private static Dictionary<string, string?> BuildOverrides(
        ConfiguratorResult connResult, ConfiguratorResult? jwtResult)
    {
        var overrides = new Dictionary<string, string?>();
        if (connResult.Value != null)
            overrides["ConnectionStrings:DefaultConnection"] = connResult.Value;
        if (jwtResult?.Value != null)
            overrides["Jwt:Secret"] = jwtResult.Value;
        return overrides;
    }

    private static IConfiguration BuildConfiguration(
        string projectPath, Dictionary<string, string?>? overrides = null)
    {
        var builder = new ConfigurationBuilder()
            .SetBasePath(projectPath)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: false)
            .AddEnvironmentVariables();

        if (overrides?.Count > 0)
            builder.AddInMemoryCollection(overrides);

        return builder.Build();
    }

    private static IServiceProvider BuildServiceProvider(IConfiguration config)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(config);
        services.AddDbContext<MiniShopContext>(options =>
        {
            var cs = config["ConnectionStrings:DefaultConnection"];
            if (!string.IsNullOrWhiteSpace(cs))
                options.UseSqlServer(cs);
        });
        return services.BuildServiceProvider();
    }

    private static async Task InitializeDatabaseAsync(IServiceProvider sp)
    {
        using var context = sp.GetService<MiniShopContext>()
            ?? throw new Exception("Cannot create database context — check connection string");

        var canConnect = await context.Database.CanConnectAsync();
        if (!canConnect)
            await context.Database.EnsureCreatedAsync();

        try
        {
            await context.Database.MigrateAsync();
        }
        catch
        {
            // DB already exists and is up-to-date — not an error
        }
    }
}
