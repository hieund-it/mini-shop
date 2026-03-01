using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace MiniShop.Tests.Features.Auth;

[Collection("EnvironmentVariable")]
public class JwtSecretValidationTests : IDisposable
{
    private readonly string? _originalJwtSecret;
    private readonly string? _originalJwtSecretLegacy;

    public JwtSecretValidationTests()
    {
        // Save original env vars to restore after test
        _originalJwtSecret = Environment.GetEnvironmentVariable("JWT__SECRET");
        _originalJwtSecretLegacy = Environment.GetEnvironmentVariable("JWT_SECRET");
    }

    [Fact]
    public void Production_WithoutJwtSecret_ThrowsOnStartup()
    {
        // ensure env vars are cleared so production validation fails
        Environment.SetEnvironmentVariable("JWT__SECRET", null);
        Environment.SetEnvironmentVariable("JWT_SECRET", null);

        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureAppConfiguration((context, conf) =>
            {
                conf.AddInMemoryCollection(new[] { new KeyValuePair<string, string?>("Jwt:Secret", string.Empty) });
            });
        });

        Assert.Throws<System.InvalidOperationException>(() => factory.CreateClient());
    }

    public void Dispose()
    {
        // Restore original env vars to avoid polluting other tests
        Environment.SetEnvironmentVariable("JWT__SECRET", _originalJwtSecret);
        Environment.SetEnvironmentVariable("JWT_SECRET", _originalJwtSecretLegacy);
    }
}
