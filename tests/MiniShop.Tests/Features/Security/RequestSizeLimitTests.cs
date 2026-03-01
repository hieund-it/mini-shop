using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MiniShop.Tests.Features.Security;

[Collection("EnvironmentVariable")]
public class RequestSizeLimitTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public RequestSizeLimitTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task LargeRequestBody_IsRejectedWith413()
    {
        // ensure a production-safe JWT secret is present so host can start
        Environment.SetEnvironmentVariable("JWT__SECRET", "testsafe-secret-that-is-at-least-32-characters!!");
        try
        {
            var factory = _factory.WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Production");
                builder.ConfigureAppConfiguration((context, conf) =>
                {
                    conf.AddInMemoryCollection(new[] { new KeyValuePair<string, string?>("Security:MaxRequestBodySize", "10") });
                });

                // replace real DB with InMemory for tests
                builder.ConfigureServices(services =>
                {
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(Microsoft.EntityFrameworkCore.DbContextOptions<MiniShop.Infrastructure.Context.MiniShopContext>));
                    if (descriptor != null) services.Remove(descriptor);

                    services.AddDbContext<MiniShop.Infrastructure.Context.MiniShopContext>(options =>
                    {
                        options.UseInMemoryDatabase("TestDb_RequestSize");
                    });
                });
            });

            var client = factory.CreateClient();
            var content = new StringContent(new string('a', 200));
            content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

            var resp = await client.PostAsync("/api/auth/login", content);
            Assert.Equal((HttpStatusCode)413, resp.StatusCode);
        }
        finally
        {
            Environment.SetEnvironmentVariable("JWT__SECRET", null);
        }
    }
}