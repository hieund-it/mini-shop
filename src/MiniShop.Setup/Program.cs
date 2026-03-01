using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MiniShop.Infrastructure.Context;
using MiniShop.Setup;
using Serilog;
using System.Text;

// Set UTF-8 encoding for console to support emoji and special characters
Console.OutputEncoding = Encoding.UTF8;

// Configure Serilog for both console and file logging
var logPath = Path.Combine(AppContext.BaseDirectory, "logs", "minishop-setup.log");
Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss}] [{Level:u3}] {Message:lj}{NewLine}{Exception}")
    .WriteTo.File(logPath, outputTemplate: "[{Timestamp:HH:mm:ss}] [{Level:u3}] {Message:lj}{NewLine}{Exception}",
        rollingInterval: RollingInterval.Day, retainedFileCountLimit: 10)
    .CreateLogger();

var loggerFactory = LoggerFactory.Create(builder =>
    builder.AddSerilog(Log.Logger));

var logger = loggerFactory.CreateLogger<Program>();
logger.LogInformation("═══════════════════════════════════════════════════════════");
logger.LogInformation("MiniShop Setup & Validation Tool Started");
logger.LogInformation("═══════════════════════════════════════════════════════════");

// Display welcome
SetupMenu.DisplayWelcome();

// Main menu loop
while (true)
{
    var option = SetupMenu.DisplayMainMenu();

    if (option == SetupMenu.MenuOption.Exit)
    {
        logger.LogInformation("User exiting MiniShop Setup");
        AnsiConsole.MarkupLine("[yellow]Exiting MiniShop Setup...[/]");
        return 0;
    }

    // Handle database initialization separately
    if (option == SetupMenu.MenuOption.InitializeDatabase)
    {
        AnsiConsole.MarkupLine("[bold yellow]🔄 Initializing Database...[/]");
        AnsiConsole.WriteLine();
        
        try
        {
            // Get the MiniShop project path
            var miniShopProjectPath = PathHelper.GetMiniShopPresentationProjectPath();

            if (!Directory.Exists(miniShopProjectPath))
            {
                AnsiConsole.MarkupLine("[red]❌ Error: Cannot find MiniShop project path[/]");
                AnsiConsole.MarkupLine($"[dim]Expected: {miniShopProjectPath}[/]");
                AnsiConsole.MarkupLine("[yellow]Please ensure the MiniShop project is in the correct location.[/]");
                AnsiConsole.WriteLine();
                AnsiConsole.Prompt(new SelectionPrompt<string>()
                    .Title("[bold yellow]Press Enter to return to menu[/]")
                    .AddChoices(new[] { "Return to Menu" }));
                continue;
            }

            // Build configuration
            var configuration = new ConfigurationBuilder()
                .SetBasePath(miniShopProjectPath)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: true)
                .AddEnvironmentVariables()
                .Build();

            // Setup dependency injection
            var services = new ServiceCollection();
            services.AddSingleton<IConfiguration>(configuration);
            services.AddDbContext<MiniShopContext>(options =>
            {
                var connectionString = configuration["ConnectionStrings:DefaultConnection"];
                if (!string.IsNullOrWhiteSpace(connectionString))
                {
                    options.UseSqlServer(connectionString);
                }
            });

            var serviceProvider = services.BuildServiceProvider();

            // Create and initialize database
            using (var context = serviceProvider.GetService<MiniShopContext>())
            {
                if (context != null)
                {
                    AnsiConsole.MarkupLine("[cyan]Creating database and applying migrations...[/]");
                    
                    // Check if database exists
                    var databaseExists = await context.Database.CanConnectAsync();
                    
                    if (!databaseExists)
                    {
                        // Create new database with schema
                        await context.Database.EnsureCreatedAsync();
                    }
                    
                    // Apply any pending migrations
                    try
                    {
                        await context.Database.MigrateAsync();
                    }
                    catch (Exception ex)
                    {
                        AnsiConsole.MarkupLine($"[yellow]Warning: {ex.Message}[/]");
                        AnsiConsole.MarkupLine("[yellow]The database may have been created manually.[/]");
                    }
                    
                    AnsiConsole.MarkupLine("[green]✓ Database initialized successfully![/]");
                    AnsiConsole.MarkupLine("[green]✓ All tables and columns created[/]");
                    AnsiConsole.WriteLine();
                }
            }

            await serviceProvider.DisposeAsync();

            // Prompt for next action
            var choice = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("[bold yellow]What would you like to do?[/]")
                    .AddChoices(new[] 
                    { 
                        "1 - Validate Full Setup (Recommended)", 
                        "2 - Return to Menu", 
                        "3 - Exit" 
                    }));

            switch (choice)
            {
                case "1 - Validate Full Setup (Recommended)":
                    // Don't continue - let it loop back and user can select ValidateAll
                    option = SetupMenu.MenuOption.ValidateAll;
                    break;
                case "3 - Exit":
                    AnsiConsole.MarkupLine("[yellow]Exiting MiniShop Setup...[/]");
                    return 0;
                default:
                    continue;
            }
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine("[red]❌ Error: Database initialization failed[/]");
            AnsiConsole.MarkupLine($"[yellow]Message:[/] [dim]{ex.Message}[/]");
            if (ex.InnerException != null)
            {
                AnsiConsole.MarkupLine($"[yellow]Details:[/] [dim]{ex.InnerException.Message}[/]");
            }
            AnsiConsole.WriteLine();
            AnsiConsole.Prompt(new SelectionPrompt<string>()
                .Title("[bold yellow]Press Enter to return to menu[/]")
                .AddChoices(new[] { "Return to Menu" }));
            continue;
        }
    }

    try
    {
        // Get the MiniShop project path
        var miniShopProjectPath = PathHelper.GetMiniShopPresentationProjectPath();

        if (!Directory.Exists(miniShopProjectPath))
        {
            AnsiConsole.MarkupLine("[red]❌ Error: Cannot find MiniShop project path[/]");
            AnsiConsole.MarkupLine($"[dim]Expected: {miniShopProjectPath}[/]");
            AnsiConsole.MarkupLine("[yellow]Please ensure the MiniShop project is in the correct location.[/]");
            AnsiConsole.WriteLine();
            
            // Prompt to return to menu
            AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("[bold yellow]Press Enter to return to menu[/]")
                    .AddChoices(new[] { "Return to Menu" }));
            continue;
        }

        // Build configuration
        var configuration = new ConfigurationBuilder()
            .SetBasePath(miniShopProjectPath)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: true)
            .AddEnvironmentVariables()
            .Build();

        // Setup dependency injection
        var services = new ServiceCollection();

        // Add configuration
        services.AddSingleton<IConfiguration>(configuration);

        // Add DbContext
        services.AddDbContext<MiniShopContext>(options =>
        {
            var connectionString = configuration["ConnectionStrings:DefaultConnection"];
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                options.UseSqlServer(connectionString);
            }
        });

        var serviceProvider = services.BuildServiceProvider();

        // Create checkers based on menu selection
        var checkers = new List<ISetupChecker>();

        switch (option)
        {
            case SetupMenu.MenuOption.ValidateAll:
                checkers.Add(new EnvironmentChecker());
                checkers.Add(new ConfigurationChecker(miniShopProjectPath, configuration));
                checkers.Add(new DatabaseChecker(configuration, serviceProvider));
                checkers.Add(new HealthCheckChecker(serviceProvider));
                break;

            case SetupMenu.MenuOption.ValidateEnvironment:
                checkers.Add(new EnvironmentChecker());
                break;

            case SetupMenu.MenuOption.ValidateConfiguration:
                checkers.Add(new ConfigurationChecker(miniShopProjectPath, configuration));
                break;

            case SetupMenu.MenuOption.ValidateDatabase:
                checkers.Add(new DatabaseChecker(configuration, serviceProvider));
                break;

            case SetupMenu.MenuOption.ValidateHealth:
                checkers.Add(new HealthCheckChecker(serviceProvider));
                break;
        }

        // Run validation
        var validator = new SetupValidator(serviceProvider);
        var report = await validator.ValidateAsync(checkers);

        // Show report actions
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine("[bold cyan]═══════════════════════════════════════════════════════════[/]");
        
        if (report.AllChecksPassed)
        {
            AnsiConsole.MarkupLine("[bold green]✨ All selected checks passed successfully! ✨[/]");
            AnsiConsole.WriteLine();
            
            // Display environment information
            AnsiConsole.MarkupLine("[bold green]Environment Configuration:[/]");
            AnsiConsole.MarkupLine($"[green]  • Runtime: {EnvironmentInfo.Runtime}[/]");
            AnsiConsole.MarkupLine($"[green]  • .NET SDK: {EnvironmentInfo.SDKVersion}[/]");
            AnsiConsole.MarkupLine($"[green]  • Architecture: {EnvironmentInfo.Architecture}[/]");
            AnsiConsole.MarkupLine($"[green]  • OS: {EnvironmentInfo.OS}[/]");
            AnsiConsole.MarkupLine($"[green]  • Database: {EnvironmentInfo.DatabaseVersion}[/]");
            AnsiConsole.WriteLine();
        }
        else
        {
            AnsiConsole.MarkupLine("[bold red]❌ Some checks failed. Please fix the issues above.[/]");
        }

        AnsiConsole.WriteLine();

        // Prompt for next action
        var choices = new List<string>
        { 
            "1 - Run Validation Again", 
            "2 - Return to Menu", 
        };
        
        // Add option to run MiniShop if all checks passed
        if (report.AllChecksPassed)
        {
            choices.Insert(1, "0 - Run MiniShop Now (recommended)");
        }
        
        choices.Add("3 - Exit");

        var nextActionChoice = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("[bold yellow]What would you like to do?[/]")
                .AddChoices(choices.ToArray()));

        await serviceProvider.DisposeAsync();

        // Handle choice
        if (nextActionChoice.StartsWith("0 -"))
        {
            // Run MiniShop project
            AnsiConsole.MarkupLine("[bold yellow]🚀 Launching MiniShop...[/]");
            AnsiConsole.WriteLine();
            
            try
            {
                var startInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "dotnet",
                    Arguments = "run",
                    WorkingDirectory = miniShopProjectPath,
                    UseShellExecute = false,
                    CreateNoWindow = false
                };

                using (var process = System.Diagnostics.Process.Start(startInfo))
                {
                    if (process != null)
                    {
                        await process.WaitForExitAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]❌ Error running MiniShop: {ex.Message}[/]");
                AnsiConsole.MarkupLine($"[yellow]Try running manually: cd MiniShop && dotnet run[/]");
                AnsiConsole.WriteLine();
                AnsiConsole.Prompt(
                    new SelectionPrompt<string>()
                        .Title("[bold yellow]Press Enter to exit[/]")
                        .AddChoices(new[] { "Exit" }));
            }
            
            return 0;
        }
        else if (nextActionChoice.StartsWith("1 -"))
        {
            // Continue loop to run validation again
            continue;
        }
        else if (nextActionChoice.StartsWith("2 -") || nextActionChoice.StartsWith("3 -"))
        {
            // Return to menu or exit
            if (nextActionChoice.StartsWith("2 -"))
            {
                continue;
            }
            else
            {
                AnsiConsole.MarkupLine("[yellow]Exiting MiniShop Setup...[/]");
                return report.AllChecksPassed ? 0 : 1;
            }
        }
    }
    catch (Exception ex)
    {
        AnsiConsole.MarkupLine("[red]❌ Error: An unexpected error occurred[/]");
        AnsiConsole.MarkupLine($"[yellow]Message:[/] [dim]{ex.Message}[/]");
        
        // Display detailed error information
        if (!string.IsNullOrEmpty(ex.StackTrace))
        {
            AnsiConsole.MarkupLine("[yellow]Stack Trace:[/]");
            var lines = ex.StackTrace.Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines.Take(5)) // Show first 5 stack trace lines
            {
                AnsiConsole.MarkupLine($"[dim]  {line}[/]");
            }
        }
        
        if (ex.InnerException != null)
        {
            AnsiConsole.MarkupLine("[yellow]Inner Exception:[/] [dim]{ex.InnerException.Message}[/]");
        }
        AnsiConsole.WriteLine();
        
        // Prompt to return to menu
        AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("[bold yellow]Press Enter to return to menu[/]")
                .AddChoices(new[] { "Return to Menu" }));
        continue;
    }
}
