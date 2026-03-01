# MiniShop.Setup - Environment Validation Console

## Overview
**MiniShop.Setup** is a console application that validates and initializes the environment for running the MiniShop API. It runs automatically before the MiniShop application starts to ensure all prerequisites are met.

## 🎯 Features

### 1. **🔧 Environment Validation**
- Checks .NET SDK version (8.0+)
- Verifies OS and runtime environment
- Validates dotnet CLI availability

### 2. **⚙️ Configuration Check**
- Verifies `appsettings.json` exists
- Validates JWT configuration (Secret, Issuer, Audience)
- Checks database connection string configuration

### 3. **🗄️ Database Check**
- Verifies SQL Server connectivity
- Checks pending migrations
- Can apply migrations automatically
- Reports applied migrations count
- Optionally applies pending migrations

### 4. **💚 Health Checks**
- Verifies all required services are registered
- Ensures dependency injection is properly configured

## How It Works

### Automatic Execution
When you run MiniShop using `dotnet run`, the setup validation runs automatically:

```bash
cd src/MiniShop
dotnet run
```

This will:
1. Execute MiniShop.Setup validation
2. Check all prerequisites
3. Report results (✅ PASS or ❌ FAIL)
4. Exit with code 0 (success) or 1 (failure)
5. If all checks pass, MiniShop starts normally

### Manual Execution
You can also run setup validation manually:

```bash
cd src/MiniShop.Setup
dotnet run
```

## Setup Report

On success, you'll see:
```
═══════════════════════════════════════════════════════════
           🚀 MiniShop Setup & Environment Checker
═══════════════════════════════════════════════════════════

📋 Running validation checks...

┌─────────────────────────┬──────────────┬─────────────────┐
│ Check                   │ Status       │ Message         │
├─────────────────────────┼──────────────┼─────────────────┤
│ 🔧 .NET Environment     │ ✅ PASS     │ ✅ Configured   │
│ ⚙️ Configuration         │ ✅ PASS     │ ✅ Configured   │
│ 🗄️ Database             │ ✅ PASS     │ ✅ Connected    │
│ 💚 Health Checks        │ ✅ PASS     │ ✅ Healthy      │
└─────────────────────────┴──────────────┴─────────────────┘

═══════════════════════════════════════════════════════════
✨ ALL CHECKS PASSED! ✨
Your environment is ready to run MiniShop
═══════════════════════════════════════════════════════════
```

On failure, you'll see detailed information about what needs to be fixed.

## Troubleshooting

### Database Connection Issues
If database checks fail:
1. Ensure SQL Server is running
2. Verify connection string in `appsettings.json`:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=.;Database=MiniShopDB;Trusted_Connection=True;TrustServerCertificate=True;"
   }
   ```
3. Apply pending migrations: `dotnet ef database update`

### JWT Configuration Missing
If JWT checks fail:
1. Verify `appsettings.json` contains:
   ```json
   "Jwt": {
     "Secret": "your-secret-key-change-this-in-production-at-least-32-characters-long",
     "Issuer": "MiniShop",
     "Audience": "MiniShop",
     "ExpiryMinutes": 60
   }
   ```

### .NET SDK Issues
If .NET checks fail:
1. Ensure .NET SDK 8.0+ is installed:
   ```bash
   dotnet --version
   ```
2. Add .NET to system PATH if needed

## Exit Codes

- **0**: All checks passed ✅
- **1**: One or more checks failed ❌

## Architecture

```
MiniShop.Setup/
├── Program.cs                 # Main entry point
├── SetupValidator.cs          # Orchestrates validation
├── Models/
│   └── CheckResult.cs         # Result model
└── Checkers/
    ├── ISetupChecker.cs       # Base interface
    ├── EnvironmentChecker.cs  # Environment validation
    ├── ConfigurationChecker.cs# Config validation
    ├── DatabaseChecker.cs     # Database validation
    └── HealthCheckChecker.cs  # Service health check
```

## Configuration

The setup validator reads configuration from:
1. `appsettings.json` (required)
2. `appsettings.Development.json` (optional)
3. Environment variables

## Integration with MiniShop

The `SetupExtensions` class in MiniShop automatically:
- Detects and runs the setup validator
- Validates environment before application starts
- Exits with code 1 if validation fails
- Allows MiniShop to start only if validation passes

## Future Enhancements

- [ ] Auto-fix capabilities (apply migrations, create default config)
- [ ] Database backup before migrations
- [ ] Detailed logging and reporting
- [ ] Integration with CI/CD pipelines
- [ ] Performance profiling checks
