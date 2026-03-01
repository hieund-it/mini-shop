using Spectre.Console;

namespace MiniShop.Setup;

/// <summary>
/// Main setup validator - orchestrates all checks and provides recommendations
/// </summary>
public class SetupValidator
{
    private readonly List<CheckResult> _results = new();
    private readonly IServiceProvider _serviceProvider;

    public SetupValidator(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task<SetupValidationReport> ValidateAsync(IEnumerable<ISetupChecker> checkers)
    {
        DisplayHeader();
        var checkerList = checkers.ToList();
        
        await RunChecksWithProgressAsync(checkerList);
        await DisplayResults();

        var report = GenerateReport();
        DisplayRecommendations(report);

        return report;
    }

    private void DisplayHeader()
    {
        AnsiConsole.MarkupLine("[bold cyan]╔═══════════════════════════════════════════════════════════╗[/]");
        AnsiConsole.MarkupLine("[bold cyan]║                                                           ║[/]");
        AnsiConsole.MarkupLine("[bold cyan]║       [bold yellow]🚀 MiniShop Setup & Environment Checker[/]        ║[/]");
        AnsiConsole.MarkupLine("[bold cyan]║                                                           ║[/]");
        AnsiConsole.MarkupLine("[bold cyan]╚═══════════════════════════════════════════════════════════╝[/]");
        AnsiConsole.WriteLine();
    }

    private async Task RunChecksWithProgressAsync(List<ISetupChecker> checkerList)
    {
        AnsiConsole.MarkupLine("[bold yellow]📋 Running validation checks...[/]");
        AnsiConsole.MarkupLine("[dim]Checking each component of your environment...[/]");
        AnsiConsole.WriteLine();

        _results.Clear();

        // Use Spectre.Console Progress so each check visually transitions from pending -> running -> done
        await AnsiConsole.Progress()
            .AutoRefresh(true)
            .AutoClear(false)
            .HideCompleted(false)
            .Columns(new ProgressColumn[]
            {
                new TaskDescriptionColumn { Alignment = Justify.Left },
                new ProgressBarColumn(),
                new PercentageColumn(),
                new SpinnerColumn()
            })
            .StartAsync(async ctx =>
            {
                foreach (var checker in checkerList)
                {
                    var task = ctx.AddTask($"[yellow]{checker.Name}[/]", maxValue: 1);
                    try
                    {
                        var result = await checker.CheckAsync();
                        _results.Add(result);

                        // Mark progress complete to trigger a visual transition
                        task.Value = 1;

                        // small pause so the user sees the transition animation
                        await Task.Delay(300);
                    }
                    catch (Exception ex)
                    {
                        _results.Add(new CheckResult
                        {
                            Name = checker.Name,
                            IsSuccess = false,
                            Message = "Error during check",
                            Details = ex.Message,
                            Type = CheckType.Environment
                        });

                        task.Value = 1;
                        await Task.Delay(300);
                    }
                }
            });

        AnsiConsole.WriteLine();
    }

    private async Task DisplayResults()
    {
        AnsiConsole.MarkupLine("[bold cyan]═══════════════════════════════════════════════════════════[/]");
        AnsiConsole.MarkupLine("[bold cyan]📊 Validation Results[/]");
        AnsiConsole.MarkupLine("[bold cyan]═══════════════════════════════════════════════════════════[/]");
        AnsiConsole.WriteLine();

        var table = new Table();
        table.Border(TableBorder.Rounded);
        table.AddColumn(new TableColumn("[bold cyan]Check[/]").Centered().Width(30));
        table.AddColumn(new TableColumn("[bold cyan]Status[/]").Centered().Width(12));
        table.AddColumn(new TableColumn("[bold cyan]Message[/]").Width(40));

        // Animate rows appearing so changes feel like transitions
        await AnsiConsole.Live(table).StartAsync(async ctx =>
        {
            foreach (var result in _results)
            {
                var status = result.IsSuccess ? "[green]✓ PASS[/]" : "[red]✗ FAIL[/]";
                var message = result.IsSuccess ? $"[green]{result.Message}[/]" : $"[red]{result.Message}[/]";
                table.AddRow(result.Name, status, message);
                ctx.Refresh();
                await Task.Delay(120); // transition timing
            }
        });

        AnsiConsole.WriteLine();

        // Display details for failed checks with small reveal transitions
        var failedChecks = _results.Where(r => !r.IsSuccess).ToList();
        if (failedChecks.Any())
        {
            AnsiConsole.MarkupLine("[bold yellow]⚠️  Details:[/]");
            foreach (var failed in failedChecks)
            {
                AnsiConsole.MarkupLine($"\n[red]{failed.Name}[/]");
                if (!string.IsNullOrEmpty(failed.Details))
                {
                    foreach (var line in failed.Details.Split('\n'))
                    {
                        if (!string.IsNullOrWhiteSpace(line))
                        {
                            AnsiConsole.MarkupLine($"  [dim]• {line}[/]");
                            await Task.Delay(60);
                        }
                    }
                }
            }
            AnsiConsole.WriteLine();
        }
    }

    private SetupValidationReport GenerateReport()
    {
        var allPassed = _results.All(r => r.IsSuccess);
        var failedChecks = _results.Where(r => !r.IsSuccess).ToList();

        var report = new SetupValidationReport
        {
            Timestamp = DateTime.Now,
            AllChecksPassed = allPassed,
            TotalChecks = _results.Count,
            PassedChecks = _results.Count(r => r.IsSuccess),
            FailedChecks = failedChecks.Count,
            Results = _results,
            FailedCheckDetails = failedChecks
        };

        return report;
    }

    private void DisplayRecommendations(SetupValidationReport report)
    {
        AnsiConsole.MarkupLine("[bold cyan]═══════════════════════════════════════════════════════════[/]");

        if (report.AllChecksPassed)
        {
            // Success panel with animation
            AnsiConsole.MarkupLine("");
            AnsiConsole.MarkupLine("[bold green]✨ SUCCESS! ✨[/]");
            AnsiConsole.MarkupLine("[bold cyan]═══════════════════════════════════════════════════════════[/]");
            AnsiConsole.MarkupLine("[green]Your environment is ready to run MiniShop![/]");
            AnsiConsole.WriteLine();
            
            AnsiConsole.MarkupLine("[bold green]✅ All Checks Passed[/]");
            AnsiConsole.MarkupLine("  [green]✓[/] .NET Environment configured");
            AnsiConsole.MarkupLine("  [green]✓[/] Configuration complete");
            AnsiConsole.MarkupLine("  [green]✓[/] Database ready");
            AnsiConsole.MarkupLine("  [green]✓[/] All services healthy");
            AnsiConsole.WriteLine();
            
            AnsiConsole.MarkupLine("[bold green]🚀 You can now run:[/]");
            AnsiConsole.MarkupLine("[cyan]  > dotnet run[/]");
            AnsiConsole.WriteLine();
        }
        else
        {
            // Failure panel - show summary
            AnsiConsole.MarkupLine("");
            AnsiConsole.MarkupLine($"[bold red]⚠️  SETUP INCOMPLETE[/]");
            AnsiConsole.MarkupLine($"[red]{report.FailedChecks} of {report.TotalChecks} checks failed[/]");
            AnsiConsole.MarkupLine("[bold cyan]═══════════════════════════════════════════════════════════[/]");
            AnsiConsole.WriteLine();

            AnsiConsole.MarkupLine("[bold yellow]📌 Failed Checks:[/]");
            foreach (var failed in report.FailedCheckDetails)
            {
                AnsiConsole.MarkupLine($"  [red]✗ {failed.Name}[/]");
                if (!string.IsNullOrEmpty(failed.Details))
                {
                    var detailLines = failed.Details.Split('\n');
                    foreach (var line in detailLines)
                    {
                        if (!string.IsNullOrWhiteSpace(line))
                        {
                            AnsiConsole.MarkupLine($"    [dim]→ {line}[/]");
                        }
                    }
                }
            }
            AnsiConsole.WriteLine();

            // Suggestions
            AnsiConsole.MarkupLine("[bold yellow]💡 Suggested Actions:[/]");
            if (report.FailedCheckDetails.Any(r => r.Name.Contains("Database")))
            {
                AnsiConsole.MarkupLine("[dim]  1. Ensure SQL Server is running[/]");
                AnsiConsole.MarkupLine("[dim]  2. Verify connection string in appsettings.json[/]");
                AnsiConsole.MarkupLine("[dim]  3. Run: [cyan]dotnet ef database update[/][dim][/]");
            }
            if (report.FailedCheckDetails.Any(r => r.Name.Contains("Configuration")))
            {
                AnsiConsole.MarkupLine("[dim]  • Check [cyan]appsettings.json[/][dim] configuration[/]");
                AnsiConsole.MarkupLine("[dim]  • Verify JWT settings are present[/]");
            }
            if (report.FailedCheckDetails.Any(r => r.Name.Contains("Environment")))
            {
                AnsiConsole.MarkupLine("[dim]  • Install .NET SDK 8.0 or higher[/]");
                AnsiConsole.MarkupLine("[dim]  • Add dotnet to system PATH[/]");
            }
            AnsiConsole.WriteLine();
        }

        AnsiConsole.MarkupLine("[bold cyan]═══════════════════════════════════════════════════════════[/]");
        AnsiConsole.WriteLine();

        // Return exit code
        Environment.ExitCode = report.AllChecksPassed ? 0 : 1;
    }
}

public class SetupValidationReport
{
    public DateTime Timestamp { get; set; }
    public bool AllChecksPassed { get; set; }
    public int TotalChecks { get; set; }
    public int PassedChecks { get; set; }
    public int FailedChecks { get; set; }
    public List<CheckResult> Results { get; set; } = new();
    public List<CheckResult> FailedCheckDetails { get; set; } = new();

    public override string ToString()
    {
        return $"Setup Validation Report\n" +
               $"Timestamp: {Timestamp:yyyy-MM-dd HH:mm:ss}\n" +
               $"Status: {(AllChecksPassed ? "✅ ALL PASSED" : "❌ FAILED")}\n" +
               $"Passed: {PassedChecks}/{TotalChecks}";
    }
}
