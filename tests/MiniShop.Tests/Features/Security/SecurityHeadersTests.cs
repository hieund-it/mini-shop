using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MiniShop.Tests.Features.Security;

[Collection("EnvironmentVariable")]
public class SecurityHeadersTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public SecurityHeadersTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ProductionResponses_ContainSecurityHeaders()
    {
        // ensure a production-safe JWT secret is present so host can start
        Environment.SetEnvironmentVariable("JWT__SECRET", "testsafe-secret-that-is-at-least-32-characters!!");
        try
        {
            var client = _factory.WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Production");
                builder.ConfigureServices(services =>
                {
                    // replace real DB with InMemory for tests
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(Microsoft.EntityFrameworkCore.DbContextOptions<MiniShop.Infrastructure.Context.MiniShopContext>));
                    if (descriptor != null) services.Remove(descriptor);

                    services.AddDbContext<MiniShop.Infrastructure.Context.MiniShopContext>(options =>
                    {
                        options.UseInMemoryDatabase("TestDb_SecurityHeaders");
                    });
                });
            }).CreateClient();

            var resp = await client.PostAsJsonAsync("/api/auth/login", new { Username = "nope", Password = "x" });

            Assert.True(resp.Headers.Contains("X-Content-Type-Options"));
            Assert.True(resp.Headers.Contains("X-Frame-Options"));
            Assert.True(resp.Headers.Contains("Referrer-Policy"));
            Assert.True(resp.Headers.Contains("Content-Security-Policy"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("JWT__SECRET", null);
        }
    }
}