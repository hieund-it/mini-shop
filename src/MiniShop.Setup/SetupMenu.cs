using Spectre.Console;
using System.Text;

namespace MiniShop.Setup;

/// <summary>
/// Interactive menu for setup options
/// </summary>
public class SetupMenu
{
    public enum MenuOption
    {
        AutoSetup,
        ValidateAll,
        ValidateEnvironment,
        ValidateConfiguration,
        ValidateDatabase,
        ValidateHealth,
        InitializeDatabase,
        Exit
    }

    public static MenuOption DisplayMainMenu()
    {
        AnsiConsole.Clear();
        AnsiConsole.MarkupLine("[bold cyan]╔═══════════════════════════════════════════════════════════╗[/]");
        AnsiConsole.MarkupLine("[bold cyan]║                                                           ║[/]");
        AnsiConsole.MarkupLine("[bold cyan]║       [bold yellow]🚀 MiniShop Setup & Environment Checker[/]             ║[/]");
        AnsiConsole.MarkupLine("[bold cyan]║                                                           ║[/]");
        AnsiConsole.MarkupLine("[bold cyan]╚═══════════════════════════════════════════════════════════╝[/]");
        AnsiConsole.WriteLine();

        var selection = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("[bold yellow]Select an action:[/]")
                .PageSize(10)
                .AddChoices(new[]
                {
                    "🚀 Auto Setup (First Run)",
                    "🔍 Validate All (recommended)",
                    "🔧 Check .NET Environment Only",
                    "⚙️  Check Configuration Only",
                    "🗄️  Check Database Only",
                    "💚 Check Services Health Only",
                    "🆕 Initialize/Reset Database",
                    "❌ Exit"
                }));

        return selection switch
        {
            "🔍 Validate All (recommended)" => MenuOption.ValidateAll,
            "🔧 Check .NET Environment Only" => MenuOption.ValidateEnvironment,
            "⚙️  Check Configuration Only" => MenuOption.ValidateConfiguration,
            "🗄️  Check Database Only" => MenuOption.ValidateDatabase,
            "💚 Check Services Health Only" => MenuOption.ValidateHealth,
            "🆕 Initialize/Reset Database" => MenuOption.InitializeDatabase,
            _ => MenuOption.Exit
        };
    }

    public static void DisplayWelcome()
    {
        AnsiConsole.MarkupLine("\n[bold green]👋 Welcome to MiniShop Setup![/]");
        AnsiConsole.MarkupLine("[dim]This tool will validate your environment and prepare to run MiniShop[/]\n");
    }

    public static void DisplayCheckingMessage(string checkName)
    {
        AnsiConsole.MarkupLine($"[bold cyan]⏳ Checking: {checkName}...[/]");
    }

    public static int PromptRetry()
    {
        var choice = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("[bold yellow]What would you like to do?[/]")
                .AddChoices(new[] 
                { 
                    "1 - Run Validation Again", 
                    "2 - Return to Menu", 
                    "3 - Exit" 
                }));

        return choice switch
        {
            "1 - Run Validation Again" => 1,
            "2 - Return to Menu" => 2,
            _ => 3
        };
    }
}
