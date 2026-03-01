namespace MiniShop.Setup.Models;

/// <summary>
/// Result of an automated configuration step in the setup wizard.
/// Value holds the configured value (secret, connection string, etc.) for use in config rebuild.
/// </summary>
public record ConfiguratorResult(bool Success, string Message, string? Details = null, string? Value = null);
