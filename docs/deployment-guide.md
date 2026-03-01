# Deployment Guide

**Last Updated**: 2026-03-01
**Version**: 1.0.0
**Status**: Production Ready (with caveats)

## Table of Contents
1. [Local Development Setup](#local-development-setup)
2. [Docker Deployment](#docker-deployment)
3. [Configuration & Secrets](#configuration--secrets)
4. [Database Migrations](#database-migrations)
5. [Troubleshooting](#troubleshooting)
6. [Production Checklist](#production-checklist)

---

## Local Development Setup

### Prerequisites
- **.NET 8.0 SDK** ([download](https://dotnet.microsoft.com/en-us/download/dotnet/8.0))
- **SQL Server 2022** (LocalDB or full install)
- **Visual Studio 2022** or **VS Code** with C# extension
- **Git** for version control

### Step 1: Clone Repository
```bash
git clone <repository-url>
cd mini-shop
```

### Step 2: Update Connection String
Edit `src/MiniShop.Presentation/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=MiniShopDB;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

For named SQL Server instance:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=<SERVER_NAME>;Database=MiniShopDB;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

### Step 3: Set JWT Secret
Edit `appsettings.json` or use environment variable:

**Option A**: Environment variable (recommended)
```bash
# Windows (PowerShell)
$env:JWT__SECRET = "your-secret-key-minimum-32-characters-long-2024"

# Windows (cmd)
set JWT__SECRET=your-secret-key-minimum-32-characters-long-2024

# Linux/macOS
export JWT__SECRET="your-secret-key-minimum-32-characters-long-2024"
```

**Option B**: appsettings.json (development only)
```json
{
  "Jwt": {
    "Secret": "your-secret-key-minimum-32-characters-long-2024",
    "Issuer": "MiniShop",
    "Audience": "MiniShop"
  }
}
```

### Step 4: Apply Database Migrations
```bash
cd src/MiniShop.Presentation
dotnet ef database update
```

Expected output:
```
Applying migration 'InitialCreate'.
Applying migration 'AddUsersTable'.
Applying migration 'AddPromotions'.
Applying migration 'AddNotificationsAndOrderUserId'.
Done.
```

### Step 5: Run Application
```bash
cd src/MiniShop.Presentation
dotnet run
```

Expected output:
```
═══════════════════════════════════════════════════════════
MiniShop Application Starting
═══════════════════════════════════════════════════════════
info: MiniShop[0]
      Now listening on: https://localhost:5001
      Now listening on: http://localhost:5000
```

### Step 6: Verify Installation
1. Open browser: https://localhost:5001/swagger
2. Test login endpoint: POST /api/auth/login
   ```json
   {
     "username": "admin",
     "password": "Admin123!"
   }
   ```
3. Check logs: `logs/minishop.log`

---

## Docker Deployment

### Prerequisites
- **Docker Desktop** ([download](https://www.docker.com/products/docker-desktop))
- **Docker Compose** (included with Docker Desktop)

### Step 1: Fix Dockerfile (CRITICAL)
**Current Issue**: Dockerfile references `MiniShop.dll` but assembly is `MiniShop.Presentation.dll`

Edit `Dockerfile` (line 32):
```dockerfile
# WRONG (current):
ENTRYPOINT ["dotnet", "MiniShop.dll"]

# CORRECT:
ENTRYPOINT ["dotnet", "MiniShop.Presentation.dll"]
```

### Step 2: Configure docker-compose.yml
**Current Issue**: Hardcoded SA password in docker-compose.yml

For **development** (safe to use as-is):
```yaml
services:
  sqlserver:
    environment:
      SA_PASSWORD: "YourPassword@123"
      ACCEPT_EULA: "Y"
```

For **production** (use environment override):
```bash
# Create .env file
SA_PASSWORD=<STRONG_PASSWORD_HERE>
JWT__SECRET=<32_CHAR_SECRET>

# Export env vars
export SA_PASSWORD
export JWT__SECRET

# Run compose with env override
docker-compose up --env-file .env
```

Better: Update docker-compose.yml to use env vars:
```yaml
services:
  sqlserver:
    environment:
      SA_PASSWORD: "${SA_PASSWORD:-YourPassword@123}"
      ACCEPT_EULA: "Y"
  minishop-api:
    environment:
      JWT__SECRET: "${JWT__SECRET}"
```

### Step 3: Build and Run
```bash
# Build images
docker-compose build

# Start services (development)
docker-compose up

# Start services (background)
docker-compose up -d

# Stop services
docker-compose down

# View logs
docker-compose logs -f minishop-api
```

Expected output:
```
minishop-api  | ═══════════════════════════════════════════════════════════
minishop-api  | MiniShop Application Starting
minishop-api  | ═══════════════════════════════════════════════════════════
minishop-api  | Now listening on: http://localhost:5000
```

### Step 4: Test Docker Deployment
```bash
# API is available at http://localhost:5000
curl -X GET http://localhost:5000/swagger

# Database should be available at localhost:1433
# Use connection string:
# Server=localhost;Database=MiniShopDB;User Id=sa;Password=YourPassword@123;TrustServerCertificate=True;
```

---

## Configuration & Secrets

### appsettings.json Structure

**Development Settings**:
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "ConnectionStrings": {
    "DefaultConnection": "Server=.;Database=MiniShopDB;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "Jwt": {
    "Secret": "dev-secret-key-32-chars-minimum",
    "Issuer": "MiniShop",
    "Audience": "MiniShop",
    "ExpiryMinutes": 60
  },
  "Security": {
    "AllowedOrigins": ["https://localhost:5001", "http://localhost:3000"],
    "MaxRequestBodySize": 10485760,
    "HstsMaxAgeDays": 365
  },
  "RateLimiting": {
    "GeneralWindowSeconds": 60,
    "GeneralPermitLimit": 100,
    "LoginWindowSeconds": 60,
    "LoginPermitLimit": 6,
    "Redis": {
      "Enabled": false,
      "ConnectionString": ""
    }
  }
}
```

### Environment Variables (Production)

**Required**:
- `JWT__SECRET` (min 32 chars) - JWT signing key
- `ConnectionStrings__DefaultConnection` - Database connection

**Optional**:
- `ASPNETCORE_ENVIRONMENT` - Environment (Production, Staging, Development)
- `ASPNETCORE_URLS` - Listening URLs
- `RateLimiting__Redis__Enabled` - Enable distributed rate limiting
- `RateLimiting__Redis__ConnectionString` - Redis connection

**Azure Key Vault Integration** (recommended):
```csharp
// In Program.cs
if (builder.Environment.IsProduction())
{
    var keyVaultUrl = new Uri(builder.Configuration["KeyVault:VaultUri"]);
    builder.Configuration.AddAzureKeyVault(keyVaultUrl, new DefaultAzureCredential());
}
```

### Secrets Management

**DO NOT**:
- [ ] Commit secrets to git
- [ ] Hardcode API keys in appsettings.json
- [ ] Share JWT secrets in plain text
- [ ] Use default SQL passwords

**DO**:
- [ ] Use environment variables
- [ ] Store secrets in Key Vault / Secrets Manager
- [ ] Rotate secrets regularly
- [ ] Use managed identities in cloud
- [ ] Audit secret access

---

## Database Migrations

### Applying Migrations

```bash
# Apply all pending migrations
dotnet ef database update

# Apply to specific migration
dotnet ef database update AddNotificationsAndOrderUserId

# List all migrations
dotnet ef migrations list
```

### Creating New Migrations

```bash
# Create migration after entity changes
dotnet ef migrations add AddFeatureXyz --context ApplicationDbContext

# Generate migration script (without applying)
dotnet ef migrations script --output migration.sql

# Script for specific migration range
dotnet ef migrations script FromMigration ToMigration --output migration.sql
```

### Rollback Migrations

```bash
# Rollback to previous migration
dotnet ef database update PreviousMigrationName

# Remove last unapplied migration
dotnet ef migrations remove

# Rollback to initial state (dangerous)
dotnet ef database update 0
```

### Migration Strategy

**Never modify existing migrations** - create new migrations instead:

```csharp
// ❌ DON'T: Modify existing migration
// AddUsersTable.cs - already applied in production

// ✅ DO: Create new migration for changes
// 2026-03-01-AddUserPhoneNumber.cs
public override void Up(MigrationBuilder migrationBuilder)
{
    migrationBuilder.AddColumn<string>(
        name: "PhoneNumber",
        table: "Users",
        type: "nvarchar(20)",
        nullable: true);
}
```

---

## Troubleshooting

### Issue: "Connection string not found"

**Cause**: Missing or invalid connection string

**Solution**:
```bash
# Check appsettings.json exists
ls src/MiniShop.Presentation/appsettings.json

# Verify SQL Server is running
sqlcmd -S (localdb)\mssqllocaldb -Q "SELECT 1"

# Update connection string for your environment
```

### Issue: "JWT secret too short for production"

**Cause**: JWT secret is less than 32 characters

**Solution**:
```bash
# Generate strong secret
$bytes = [byte[]]::new(32)
[System.Security.Cryptography.RNGCryptoServiceProvider]::new().GetBytes($bytes)
[Convert]::ToBase64String($bytes)

# Set environment variable
$env:JWT__SECRET = "<generated-secret>"
```

### Issue: "Database migration failed"

**Cause**: Schema conflict or migration corruption

**Solution**:
```bash
# Check migration status
dotnet ef migrations list

# View pending migrations
dotnet ef database info

# Rollback and retry
dotnet ef database update PreviousMigration
dotnet ef database update TargetMigration
```

### Issue: "Docker container fails to start"

**Cause**: Often Dockerfile assembly name mismatch

**Solution**:
```bash
# Check Dockerfile ENTRYPOINT
grep ENTRYPOINT Dockerfile

# Should be:
# ENTRYPOINT ["dotnet", "MiniShop.Presentation.dll"]

# View container logs
docker-compose logs minishop-api

# Rebuild image
docker-compose build --no-cache
```

### Issue: "Cannot connect to SQL Server in Docker"

**Cause**: Network or service startup timing

**Solution**:
```bash
# Check SQL Server is healthy
docker-compose exec sqlserver /opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P YourPassword@123 -Q "SELECT 1"

# Check network
docker network inspect minishop-network

# View connection string in docker-compose
# Should use: Server=sqlserver;Database=MiniShopDB;...
```

### Issue: "Rate limiting blocking legitimate requests"

**Cause**: IP-based limit per minute exceeded

**Solution**:
```json
{
  "RateLimiting": {
    "GeneralPermitLimit": 200,
    "LoginPermitLimit": 10
  }
}
```

### Issue: "SignalR WebSocket connection fails"

**Cause**: JWT not provided or invalid

**Solution**:
```javascript
// JavaScript client
const connection = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/notifications?access_token=" + token)
    .withAutomaticReconnect()
    .build();
```

---

## Production Checklist

Before deploying to production:

### Security
- [ ] JWT secret is minimum 32 characters
- [ ] JWT secret NOT in appsettings.json (environment only)
- [ ] Database password is strong (min 12 chars, mixed case, numbers, symbols)
- [ ] No hardcoded credentials in code
- [ ] CORS whitelist is restrictive (no *)
- [ ] HTTPS enforced (no HTTP in production)
- [ ] Security headers enabled (HSTS, CSP, etc.)
- [ ] HTTPS certificates valid and not self-signed
- [ ] SQL Server authentication enabled (not shared)

### Configuration
- [ ] Connection strings use production SQL Server
- [ ] Logging level set to Information (not Debug)
- [ ] Environment variable set to Production
- [ ] All required environment variables populated
- [ ] appsettings.Production.json reviewed
- [ ] Health check endpoints configured
- [ ] Timezone synchronized across servers

### Database
- [ ] Backups configured and tested
- [ ] Migration scripts tested on staging
- [ ] Database indexes optimized
- [ ] Query performance validated
- [ ] Connection pooling configured
- [ ] Database growth projections reviewed

### Deployment
- [ ] Docker images built and scanned for vulnerabilities
- [ ] Container registry credentials secured
- [ ] Load balancer configured (if multi-instance)
- [ ] Database connection pooling verified
- [ ] Startup sequence documented
- [ ] Rollback procedure documented
- [ ] Health checks configured

### Monitoring & Logging
- [ ] Serilog configured for file/cloud ingestion
- [ ] Log aggregation service connected
- [ ] Alerts configured for errors
- [ ] Application Performance Monitoring (APM) enabled
- [ ] Request tracing (correlation IDs) verified
- [ ] Metrics collection enabled

### Testing
- [ ] Production smoke tests pass
- [ ] Load testing completed (target: 100+ RPS)
- [ ] Failover testing completed
- [ ] Disaster recovery plan in place
- [ ] Security scanning completed (OWASP top 10)
- [ ] Penetration testing completed (recommended)

### Documentation
- [ ] Runbook completed (procedures for common tasks)
- [ ] Incident response plan documented
- [ ] Escalation procedures defined
- [ ] Team trained on deployment/rollback
- [ ] API documentation up-to-date

---

## Deployment Strategies

### Blue-Green Deployment
```bash
# Deploy new version to "Green" environment
docker-compose -f docker-compose.green.yml up -d

# Run smoke tests
curl http://green-api:5000/health

# Switch load balancer from Blue to Green
# (depends on your load balancer)

# Keep Blue running for quick rollback
```

### Rolling Deployment
```bash
# For multi-instance setup
# 1. Deploy to instance 1, health check
# 2. Remove from load balancer, deploy, add back
# 3. Repeat for instance 2, 3, etc.
```

### Canary Deployment
```bash
# Route 10% traffic to new version
# Monitor error rates and metrics
# Gradually increase traffic (10% → 25% → 50% → 100%)
# Rollback immediately if errors spike
```

---

## Post-Deployment Verification

### Smoke Tests
```bash
# Health check
curl https://api.minishop.com/health

# API accessibility
curl https://api.minishop.com/swagger

# Database connectivity
curl -X GET https://api.minishop.com/api/products -H "Authorization: Bearer <token>"

# SignalR connectivity
# Open WebSocket to wss://api.minishop.com/hubs/notifications
```

### Monitoring Queries
```bash
# Check error rates
SELECT COUNT(*) FROM logs WHERE Level = 'Error' AND Timestamp > DATEADD(HOUR, -1, GETUTCDATE())

# Check response times
SELECT AVG(ResponseTime) FROM requests WHERE Timestamp > DATEADD(HOUR, -1, GETUTCDATE())

# Check database connections
SELECT COUNT(*) FROM sys.dm_exec_sessions WHERE database_id = DB_ID()
```

---

## Scaling Considerations

### Vertical Scaling (More Resources)
- Increase CPU, memory, disk
- Increase SQL Server resource allocation
- Works up to OS/hardware limits

### Horizontal Scaling (More Instances)
1. Set up load balancer (nginx, Azure LB, AWS ALB)
2. Configure connection strings to shared database
3. Enable Redis for distributed rate limiting:
   ```json
   {
     "RateLimiting": {
       "Redis": {
         "Enabled": true,
         "ConnectionString": "redis-cluster-host:6379"
       }
     }
   }
   ```
4. Enable SignalR backplane:
   ```csharp
   services.AddSignalR().AddStackExchangeRedis(redisConnectionString);
   ```
5. Use sticky sessions (or stateless design preferred)

---

## Rollback Procedure

If deployment fails:

```bash
# 1. Stop current deployment
docker-compose down

# 2. Checkout previous version
git checkout <previous-tag>

# 3. Rebuild image
docker-compose build

# 4. Start previous version
docker-compose up -d

# 5. Verify services
docker-compose ps
curl http://localhost:5000/health

# 6. Investigate issue
docker-compose logs > deployment-failure.log
```

---

## Support & Escalation

### Common Issues Contact
- **Database Issues**: DBA team
- **Docker/Infrastructure**: DevOps team
- **Application Bugs**: Development team
- **Security Issues**: Security team

### Incident Response SLA
- **Critical (down)**: 15 minutes response
- **High (degraded)**: 1 hour response
- **Medium (bug)**: 4 hours response
- **Low (enhancement)**: Next business day

---

**Last Updated**: 2026-03-01
**Maintained By**: DevOps Team
**Next Review**: 2026-04-01
