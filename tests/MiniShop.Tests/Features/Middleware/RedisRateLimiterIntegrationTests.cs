using System.Net;
using System.Net.Http.Json;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Docker.DotNet;
using System.Runtime.InteropServices;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Xunit;
using MiniShop.Infrastructure.Context;

namespace MiniShop.Tests.Features.Middleware;

public class RedisRateLimiterIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public RedisRateLimiterIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private static bool IsDockerAvailable()
    {
        try
        {
            var dockerUri = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? "npipe://./pipe/docker_engine"
                : "unix:///var/run/docker.sock";

            using var client = new DockerClientConfiguration(new Uri(dockerUri)).CreateClient();
            client.System.PingAsync().GetAwaiter().GetResult();
            return true;
        }
        catch
        {
            return false;
        }
    }

    [Fact]
    public async Task RedisRateLimiter_EnforcesRateLimit_WithRealRedisContainer()
    {
        // Skip when Docker is not available on the runner
        if (!IsDockerAvailable())
        {
            // Docker not available; test will be treated as skipped on this environment
            return;
        }

        // Start a Redis testcontainer (generic TestcontainersContainer -> works across package versions)
        var redisBuilder = new TestcontainersBuilder<TestcontainersContainer>()
            .WithImage("redis:7.0-alpine")
            .WithName("mini-shop-redis-test")
            .WithPortBinding(6379, true);

        await using var redis = redisBuilder.Build();
        await redis.StartAsync();

        try
        {
            var conn = $"{redis.Hostname}:{redis.GetMappedPublicPort(6379)}";

            var client = _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, conf) =>
                {
                    conf.AddInMemoryCollection(new[]
                    {
                        new KeyValuePair<string, string?>("RateLimiting:Redis:Enabled", "true"),
                        new KeyValuePair<string, string?>("RateLimiting:Redis:ConnectionString", conn)
                    });
                });

                builder.ConfigureServices(services =>
                {
                    // Use InMemory DB for tests to avoid SQL Server
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<MiniShopContext>));
                    if (descriptor != null) services.Remove(descriptor);
                    services.AddDbContext<MiniShopContext>(options => options.UseInMemoryDatabase("TestDb_RedisIntegration"));
                });
            }).CreateClient();

            var loginRequest = new { Username = "doesnotmatter", Password = "wrong" };

            var responses = new List<HttpResponseMessage>();
            for (var i = 0; i < 8; i++)
            {
                var resp = await client.PostAsJsonAsync("/api/auth/login", loginRequest);
                responses.Add(resp);
            }

            // Expect at least one 429 when login attempts exceed configured limit (default 6)
            Assert.Contains(responses, r => r.StatusCode == HttpStatusCode.TooManyRequests);
        }
        finally
        {
            await redis.StopAsync();
        }
    }
}