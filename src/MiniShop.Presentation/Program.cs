using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MiniShop.Application.Behaviors;
using MiniShop.Infrastructure.Context;
using MiniShop.Infrastructure.Hubs;
using MiniShop.Infrastructure.Middleware;
using MiniShop.Infrastructure.Seeders;
using MiniShop.Core.Interfaces;
using MiniShop.Infrastructure.Services;
using MiniShop.Infrastructure.Setup;
using MiniShop.Application.Features.Products.Handlers;
using Serilog;
using System.Text;
using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

// Configure Serilog logger for MiniShop
// In Docker, LOG_DIR env var is set to /app/logs (the mounted volume).
// In development, fall back to <repo-root>/logs via relative traversal from build output dir.
var logDir = Environment.GetEnvironmentVariable("LOG_DIR")
    ?? Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "logs");
var logPath = Path.Combine(logDir, "minishop.log");
Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss}] [{Level:u3}] {Message:lj}{NewLine}{Exception}")
    .WriteTo.File(logPath, outputTemplate: "[{Timestamp:HH:mm:ss}] [{Level:u3}] {Message:lj}{NewLine}{Exception}",
        rollingInterval: RollingInterval.Day, retainedFileCountLimit: 10)
    .CreateLogger();

try
{
    Log.Information("═══════════════════════════════════════════════════════════");
    Log.Information("MiniShop Application Starting");
    Log.Information("═══════════════════════════════════════════════════════════");

    var builder = WebApplication.CreateBuilder(args);

    // Add Serilog logging
    builder.Logging.ClearProviders();
    builder.Host.UseSerilog(Log.Logger);
    builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", Microsoft.Extensions.Logging.LogLevel.Warning);

    // Validate environment and setup before starting the application
    builder.Configuration.ValidateEnvironment();

    // Add services to the container
    builder.Services.AddControllers();

    // Add Swagger/OpenAPI
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();

    // Add JWT Authentication - prefer environment variable (JWT__SECRET or JWT_SECRET) then appsettings
    // - Environment-first approach: in production the secret MUST come from env/KeyVault (see fail-fast check below)
    // - Supports hierarchical env name `JWT__SECRET` (ASP.NET configuration binding) and legacy `JWT_SECRET`
    var jwtSecretEnv = Environment.GetEnvironmentVariable("JWT__SECRET") ?? Environment.GetEnvironmentVariable("JWT_SECRET");
    var jwtSecret = jwtSecretEnv ?? builder.Configuration["Jwt:Secret"];
    var jwtIssuer = builder.Configuration["Jwt:Issuer"];
    var jwtAudience = builder.Configuration["Jwt:Audience"];

    // In production require the secret to come from environment (do not rely on appsettings.json)
    // Fail-fast: prevents the app from starting with a secret stored in source-controlled config by mistake
    if (builder.Environment.IsProduction() && string.IsNullOrEmpty(jwtSecretEnv))
    {
        throw new InvalidOperationException("In production the JWT secret must be provided via environment variable 'JWT__SECRET' or 'JWT_SECRET'.");
    }

    if (string.IsNullOrEmpty(jwtSecret) || string.IsNullOrEmpty(jwtIssuer) || string.IsNullOrEmpty(jwtAudience))
    {
        throw new InvalidOperationException("JWT configuration is missing (check environment variables and configuration).");
    }

    // Enforce minimum length for production
    if (jwtSecret.Length < 32)
    {
        if (!builder.Environment.IsDevelopment())
        {
            throw new InvalidOperationException("JWT secret is too short for production (minimum 32 characters). Set a secure secret via environment variables or a secret store.");
        }

        Log.Warning("JWT secret length is less than 32 characters — acceptable for development only.");
    }

    var key = Encoding.ASCII.GetBytes(jwtSecret);
    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };

        // SignalR: browsers cannot set Authorization header for WebSocket connections,
        // so the JWT is passed as a query string parameter: ?access_token=<jwt>
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) &&
                    path.StartsWithSegments("/hubs/notifications"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

    builder.Services.AddAuthorization();
    builder.Services.AddProblemDetails();

    // Add SignalR with camelCase JSON serialization for WebSocket real-time notifications
    builder.Services.AddSignalR()
        .AddJsonProtocol(options =>
        {
            options.PayloadSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        });

    // Register notification service (scoped matches handler lifetime)
    builder.Services.AddScoped<INotificationService, SignalRNotificationService>();

    // Add Scrutor for auto registration (scan both web + application assemblies)
    builder.Services.Scan(scan => scan
        .FromAssemblies(typeof(Program).Assembly, typeof(MiniShop.Application.Features.Products.Handlers.GetAllProductsQueryHandler).Assembly)
        .AddClasses(classes => classes
            .AssignableTo(typeof(IRequestHandler<,>))
            .Where(type => !type.IsGenericTypeDefinition))
        .AsImplementedInterfaces()
        .WithScopedLifetime());

    // Register IMediator
    builder.Services.AddScoped<IMediator>(sp => new Mediator(type => sp.GetService(type)!));

    // Register FluentValidation validators and MediatR pipeline behavior
    builder.Services.AddValidatorsFromAssembly(MiniShop.Application.AssemblyReference.Assembly);
    builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

    // Add Entity Framework and SQL Server
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

    builder.Services.AddDbContext<MiniShopContext>(options =>
        options.UseSqlServer(connectionString));

    // Add Services
    builder.Services.AddScoped<ITokenService, JwtTokenService>();

    // Add Database Seeder
    builder.Services.AddScoped<DatabaseSeeder>();

    // Health checks — liveness (app running) + readiness (SQL Server reachable)
    builder.Services.AddHealthChecks()
        .AddSqlServer(connectionString!, name: "sql-server", tags: ["db", "ready"]);

    // Configure Kestrel request limits (defensive)
    // Default set to 10 MB to protect against large/accidental uploads; change via Security:MaxRequestBodySize
    var maxRequestBody = builder.Configuration.GetValue<long?>("Security:MaxRequestBodySize") ?? 10_485_760;
    builder.WebHost.ConfigureKestrel(options =>
    {
        options.Limits.MaxRequestBodySize = maxRequestBody;
    });

    // Add Rate Limiting (global + per-endpoint possible)
    // - In clustered deployments enable `RateLimiting:Redis:Enabled` and set `RateLimiting:Redis:ConnectionString` to use Redis-backed limiter.
    // - Otherwise the in-memory `AddRateLimiter` is used (suitable for single-instance or dev).
    var redisEnabled = builder.Configuration.GetValue<bool>("RateLimiting:Redis:Enabled", false);
    var redisConn = builder.Configuration["RateLimiting:Redis:ConnectionString"];

    if (redisEnabled && !string.IsNullOrEmpty(redisConn))
    {
        // Register Redis connection and Redis-backed limiter service
        builder.Services.AddSingleton<StackExchange.Redis.IConnectionMultiplexer>(_ => StackExchange.Redis.ConnectionMultiplexer.Connect(redisConn));
        builder.Services.AddSingleton<MiniShop.Infrastructure.Services.RedisRateLimiter>();
        // Redis middleware will be added to the pipeline later
    }
    else
    {
        builder.Services.AddRateLimiter(options =>
        {
            var generalLimit = builder.Configuration.GetValue<int>("RateLimiting:GeneralPermitLimit", 100);
            var generalWindow = TimeSpan.FromSeconds(builder.Configuration.GetValue<int>("RateLimiting:GeneralWindowSeconds", 60));

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            {
                var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = generalLimit,
                    Window = generalWindow,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 0
                });
            });

            var loginLimit = builder.Configuration.GetValue<int>("RateLimiting:LoginPermitLimit", 6);
            var loginWindow = TimeSpan.FromSeconds(builder.Configuration.GetValue<int>("RateLimiting:LoginWindowSeconds", 60));
            options.AddPolicy("LoginPolicy", context =>
            {
                var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetFixedWindowLimiter($"login:{ip}", _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = loginLimit,
                    Window = loginWindow,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 0
                });
            });

            options.RejectionStatusCode = 429;
        });
    }

    // Add CORS — read allowed origins from configuration (do NOT allow all in production)
    var allowedOrigins = builder.Configuration.GetSection("Security:AllowedOrigins").Get<string[]>() ?? new[] { "https://localhost:5001" };
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("DefaultCorsPolicy", policy =>
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials(); // Required for SignalR WebSocket connections
        });
    });

    var app = builder.Build();

    // Migrate database on startup and seed data
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<MiniShopContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

        logger.LogInformation("⚙️  Initializing database");

        // Check if database exists, if not create it
        var databaseExists = await dbContext.Database.CanConnectAsync();
        if (!databaseExists)
        {
            await dbContext.Database.EnsureCreatedAsync();
        }

        // Apply pending migrations if any (skip for InMemory provider used in tests)
        var providerName = dbContext.Database.ProviderName ?? string.Empty;
        var isInMemory = providerName.IndexOf("InMemory", StringComparison.OrdinalIgnoreCase) >= 0;
        if (!isInMemory)
        {
            try
            {
                var pendingMigrations = (await dbContext.Database.GetPendingMigrationsAsync()).ToList();
                if (pendingMigrations.Count > 0)
                {
                    await dbContext.Database.MigrateAsync();
                }
            }
            catch (Exception migrationEx)
            {
                logger.LogError(migrationEx, "Database migration failed — application may be running on an incomplete schema");
                throw; // Fail-fast: a partial migration leaves the schema in an unknown state
            }
        }

        // Only seed in Development — seeder creates demo accounts with known passwords
        if (app.Environment.IsDevelopment())
        {
            var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
            await seeder.SeedAsync();
        }

        logger.LogInformation("✅ Database initialized successfully");
    }

    // Configure the HTTP request pipeline
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    // Correlation ID — must run first so ExceptionHandlingMiddleware can read it
    app.UseMiddleware<CorrelationIdMiddleware>();

    // H2: Resolve real client IP from X-Forwarded-For when behind a reverse proxy (nginx, ALB, Azure FD).
    // Without this, rate limiting and logging use the proxy IP — not the actual client IP.
    app.UseForwardedHeaders(new ForwardedHeadersOptions
    {
        ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
    });

    // Centralized exception handling — before HTTPS redirect so exceptions in redirect logic are caught
    app.UseMiddleware<ExceptionHandlingMiddleware>();

    app.UseHttpsRedirection();

    // Enforce request size early in the pipeline (also configured at Kestrel level)
    var maxReqBody = builder.Configuration.GetValue<long?>("Security:MaxRequestBodySize");
    if (maxReqBody.HasValue)
    {
        app.Use(async (context, next) =>
        {
            if (context.Request.ContentLength.HasValue && context.Request.ContentLength.Value > maxReqBody.Value)
            {
                context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                await context.Response.WriteAsync("Request payload too large.");
                return;
            }

            await next();
        });
    }

    // Choose limiter middleware: Redis-backed middleware (clustered) or built-in in-memory limiter
    // Prefer Redis middleware at runtime when configured so limits are consistent across instances.
    var redisEnabledAtRuntime = builder.Configuration.GetValue<bool>("RateLimiting:Redis:Enabled", false) && !string.IsNullOrEmpty(builder.Configuration["RateLimiting:Redis:ConnectionString"]);
    if (redisEnabledAtRuntime)
    {
        app.UseMiddleware<MiniShop.Infrastructure.Middleware.RedisRateLimitingMiddleware>();
    }
    else
    {
        app.UseRateLimiter();
    }

    // Use the configured CORS policy (do not use AllowAny in production)
    app.UseCors("DefaultCorsPolicy");

    // Security headers
    if (!app.Environment.IsDevelopment())
    {
        var hstsDays = builder.Configuration.GetValue<int?>("Security:HstsMaxAgeDays") ?? 30;
        app.UseHsts();
        app.Use(async (context, next) =>
        {
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            context.Response.Headers["X-Frame-Options"] = "DENY";
            context.Response.Headers["Referrer-Policy"] = "no-referrer";
            context.Response.Headers["Permissions-Policy"] = "geolocation=(); microphone=()";

            // Basic CSP for API (adjust if serving UI from same app)
            context.Response.Headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none';";

            await next();
        });
    }

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    // Map SignalR hub — JWT passed via ?access_token=<jwt> query string for WebSocket clients
    app.MapHub<NotificationHub>("/hubs/notifications");

    // Health endpoints — anonymous access required (no JWT), used by Docker HEALTHCHECK + load balancers
    app.MapHealthChecks("/health").AllowAnonymous();
    app.MapHealthChecks("/health/live", new HealthCheckOptions
    {
        Predicate = _ => false  // liveness: always 200 if app process is running
    }).AllowAnonymous();
    app.MapHealthChecks("/health/ready", new HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains("ready")  // readiness: only passes when DB is reachable
    }).AllowAnonymous();

    Log.Information("MiniShop Application running");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "MiniShop Application terminated unexpectedly");
}
finally
{
    Log.Information("═══════════════════════════════════════════════════════════");
    Log.Information("MiniShop Application Stopped");
    Log.Information("═══════════════════════════════════════════════════════════");
    Log.CloseAndFlush();
}

