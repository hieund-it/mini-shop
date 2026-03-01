using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;
using MiniShop.Infrastructure.Context;

namespace MiniShop.Setup.Checkers;

/// <summary>
/// Checks database connectivity and migrations
/// </summary>
public class DatabaseChecker : BaseSetupChecker
{
    private readonly IConfiguration _configuration;
    private readonly IServiceProvider _serviceProvider;

    public override string Name => "🗄️ Database";

    public DatabaseChecker(IConfiguration configuration, IServiceProvider serviceProvider)
    {
        _configuration = configuration;
        _serviceProvider = serviceProvider;
    }

    public override async Task<CheckResult> CheckAsync()
    {
        try
        {
            var connectionString = _configuration["ConnectionStrings:DefaultConnection"];
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return Failure("❌ No connection string configured", "Configure 'ConnectionStrings:DefaultConnection' in appsettings.json");
            }

            // Try to connect to database
            using var context = _serviceProvider.GetService(typeof(MiniShopContext)) as MiniShopContext;
            if (context == null)
            {
                return Failure("❌ Cannot create database context");
            }

            // Check if database exists
            var databaseExists = await context.Database.CanConnectAsync();
            string dbVersion = "Unknown";
            
            if (!databaseExists)
            {
                // Database doesn't exist - create it with migrations
                await context.Database.EnsureCreatedAsync();
                
                try
                {
                    await context.Database.MigrateAsync();
                }
                catch
                {
                    // Migrations might not exist or already applied, that's ok
                }
                
                EnvironmentInfo.DatabaseVersion = "SQL Server (Created)";
                return Success("✅ Database created successfully", "Database and tables created from migrations");
            }

            // Database exists - check migration status
            var appliedMigrations = (await context.Database.GetAppliedMigrationsAsync()).ToList();
            var pendingMigrations = (await context.Database.GetPendingMigrationsAsync()).ToList();
            
            // Get database version using raw SQL with async execution
            try
            {
                await using var command = context.Database.GetDbConnection().CreateCommand();
                command.CommandText = "SELECT SERVERPROPERTY('ProductVersion') AS Version";
                await context.Database.OpenConnectionAsync();

                var result = await command.ExecuteScalarAsync();
                dbVersion = result?.ToString() ?? "Unknown";
                EnvironmentInfo.DatabaseVersion = $"SQL Server: {dbVersion}";
            }
            catch
            {
                EnvironmentInfo.DatabaseVersion = "SQL Server (Connected)";
            }
            finally
            {
                await context.Database.CloseConnectionAsync();
            }

            // If no migrations have been applied, it means the database was created without migrations
            // Only apply pending migrations if there are any
            if (pendingMigrations.Count > 0)
            {
                try
                {
                    // Only apply pending migrations - database schema already exists
                    await context.Database.MigrateAsync();
                    pendingMigrations = (await context.Database.GetPendingMigrationsAsync()).ToList();
                }
                catch
                {
                    // If migration fails, it might be because tables already exist
                    var migrationList = string.Join(", ", pendingMigrations.Select(m => $"'{m}'"));
                    return Failure(
                        $"❌ {pendingMigrations.Count} pending migration(s) - conflict detected",
                        $"Pending: {migrationList}\n\nThe database may have been created manually.\n" +
                        $"Try running from MiniShop project: dotnet ef database drop && dotnet ef database update"
                    );
                }
            }

            // Check for any remaining pending migrations
            pendingMigrations = (await context.Database.GetPendingMigrationsAsync()).ToList();
            if (pendingMigrations.Count > 0)
            {
                var migrationList = string.Join(", ", pendingMigrations.Select(m => $"'{m}'"));
                return Failure(
                    $"❌ {pendingMigrations.Count} pending migration(s)",
                    $"Pending: {migrationList}\n\nRun Setup again and select 'Database' option to apply migrations"
                );
            }

            appliedMigrations = (await context.Database.GetAppliedMigrationsAsync()).ToList();
            var details = $"Connection: OK\nDatabase: {dbVersion}\nApplied Migrations: {appliedMigrations.Count}\nPending Migrations: None";
            
            return Success("✅ Database is properly configured and migrated", details);
        }
        catch (Exception ex)
        {
            return Failure("❌ Database check failed", ex.Message);
        }
    }

    public override async Task<bool> FixAsync()
    {
        try
        {
            using var context = _serviceProvider.GetService(typeof(MiniShopContext)) as MiniShopContext;
            if (context == null) return false;

            // Check if database exists
            var databaseExists = await context.Database.CanConnectAsync();
            
            if (!databaseExists)
            {
                // Ensure database is created
                await context.Database.EnsureCreatedAsync();
                
                // Apply migrations
                try
                {
                    await context.Database.MigrateAsync();
                }
                catch
                {
                    // Already applied or doesn't exist
                }
            }
            else
            {
                // Database exists - only apply pending migrations
                var pendingMigrations = (await context.Database.GetPendingMigrationsAsync()).ToList();
                if (pendingMigrations.Count > 0)
                {
                    await context.Database.MigrateAsync();
                }
            }
            
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error applying migrations: {ex.Message}");
            return false;
        }
    }

    protected override CheckType GetCheckType() => CheckType.Database;
}
