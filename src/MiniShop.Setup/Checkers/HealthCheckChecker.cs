using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MiniShop.Infrastructure.Context;

namespace MiniShop.Setup.Checkers;

/// <summary>
/// Health check for critical services
/// </summary>
public class HealthCheckChecker : BaseSetupChecker
{
    private readonly IServiceProvider _serviceProvider;

    public override string Name => "💚 Health Checks";

    public HealthCheckChecker(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public override async Task<CheckResult> CheckAsync()
    {
        return await Task.Run(() =>
        {
            var issues = new List<string>();

            try
            {
                // Check if all required services can be resolved
                var requiredServices = new[]
                {
                    (typeof(MiniShopContext), "Database Context"),
                    (typeof(IConfiguration), "Configuration Service")
                };

                foreach (var (serviceType, serviceName) in requiredServices)
                {
                    try
                    {
                        var instance = _serviceProvider.GetService(serviceType);
                        if (instance == null)
                        {
                            issues.Add($"{serviceName} ({serviceType.Name}) is not registered");
                        }
                    }
                    catch (Exception ex)
                    {
                        issues.Add($"Cannot resolve {serviceName} ({serviceType.Name}): {ex.Message}");
                    }
                }

                if (issues.Count > 0)
                {
                    return Failure("❌ Some services are not configured", string.Join("\n", issues));
                }

                return Success("✅ All required services are available");
            }
            catch (Exception ex)
            {
                return Failure("❌ Health check failed", ex.Message);
            }
        });
    }

    protected override CheckType GetCheckType() => CheckType.Services;
}
