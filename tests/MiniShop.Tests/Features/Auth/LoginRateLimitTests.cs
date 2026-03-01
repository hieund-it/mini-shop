using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniShop.Infrastructure.Context;
using MiniShop.Presentation;
using Xunit;

namespace MiniShop.Tests.Features.Auth;

public class LoginRateLimitTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public LoginRateLimitTests(WebApplicationFactory<Program> factory)
    {
        // Program.cs validates JWT__SECRET before builder.Build() — env var must be set before the host starts.
        // ConfigureAppConfiguration runs too late (after builder.Configuration is already read).
        Environment.SetEnvironmentVariable("JWT__SECRET", "test-secret-key-minimum-32-characters");
        _factory = factory;
    }

    [Fact]
    public async Task LoginEndpoint_IsRateLimited_WhenRequestsExceedLimit()
    {
        // Arrange
        var client = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // Replace real DB context with InMemory for tests
                var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<MiniShopContext>));
                if (descriptor != null) services.Remove(descriptor);

                services.AddDbContext<MiniShopContext>(options =>
                {
                    options.UseInMemoryDatabase("TestDb_LoginRateLimit");
                });
            });
        }).CreateClient();

        var loginRequest = new { Username = "doesnotmatter", Password = "wrong" };

        // Act - perform requests more than the configured login permit limit (default 6 in appsettings)
        var responses = new List<HttpResponseMessage>();
        for (var i = 0; i < 8; i++)
        {
            var resp = await client.PostAsJsonAsync("/api/auth/login", loginRequest);
            responses.Add(resp);
        }

        // Assert - at least one response should be 429 Too Many Requests
        Assert.Contains(responses, r => r.StatusCode == HttpStatusCode.TooManyRequests);
    }
}
