using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Moq;
using StackExchange.Redis;
using Xunit;
using MiniShop.Infrastructure.Context;

namespace MiniShop.Tests.Features.Middleware;

public class RateLimitingMiddlewareTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public RateLimitingMiddlewareTests(WebApplicationFactory<Program> factory)
    {
        // Program.cs validates JWT__SECRET before builder.Build() — env var must be set before the host starts
        Environment.SetEnvironmentVariable("JWT__SECRET", "test-secret-key-minimum-32-characters");
        _factory = factory;
    }


    [Fact]
    public void InMemoryRateLimiter_IsRegistered_WhenRedisDisabled()
    {
        // Arrange
        var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((context, conf) =>
            {
                // Explicitly disable Redis so Program.cs uses in-memory AddRateLimiter path
                conf.AddInMemoryCollection(new[]
                {
                    new KeyValuePair<string, string?>("RateLimiting:Redis:Enabled", "false")
                });
            });

            builder.ConfigureServices(services =>
            {
                // Inspect registration for framework rate-limiting services
                var hasRateLimitingServices = services.Any(d =>
                    (d.ServiceType?.FullName ?? string.Empty).Contains("RateLimiting", StringComparison.OrdinalIgnoreCase)
                    || (d.ImplementationType?.FullName ?? string.Empty).Contains("RateLimiting", StringComparison.OrdinalIgnoreCase));

                var hasMultiplexer = services.Any(d => d.ServiceType == typeof(IConnectionMultiplexer));
                services.AddSingleton(new ServicePresence2 { HasInMemoryRateLimiter = hasRateLimitingServices, HasMultiplexer = hasMultiplexer });

                // Replace DB with InMemory to avoid SQL Server during startup
                var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<MiniShopContext>));
                if (descriptor != null) services.Remove(descriptor);
                services.AddDbContext<MiniShopContext>(options => options.UseInMemoryDatabase("TestDb_InMemoryRateLimiter"));
            });
        });

        // Act
        using var scope = factory.Services.CreateScope();
        var marker = scope.ServiceProvider.GetRequiredService<ServicePresence2>();

        // Assert
        Assert.True(marker.HasInMemoryRateLimiter, "In-memory rate-limiting services should be registered when Redis is disabled");
        Assert.False(marker.HasMultiplexer, "IConnectionMultiplexer should NOT be registered when Redis is disabled");
    }

    private class ServicePresence2
    {
        public bool HasInMemoryRateLimiter { get; set; }
        public bool HasMultiplexer { get; set; }
    }
}
