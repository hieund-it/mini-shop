namespace MiniShop.Setup;

/// <summary>
/// Represents the result of a setup validation check
/// </summary>
public class CheckResult
{
    public string Name { get; set; } = string.Empty;
    public bool IsSuccess { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Details { get; set; }
    public CheckType Type { get; set; }
}

public enum CheckType
{
    Environment,
    Configuration,
    Database,
    Services
}
