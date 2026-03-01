using Spectre.Console;

namespace MiniShop.Setup.Checkers;

/// <summary>
/// Base interface for all setup checkers
/// </summary>
public interface ISetupChecker
{
    string Name { get; }
    Task<CheckResult> CheckAsync();
    Task<bool> FixAsync();
}

/// <summary>
/// Base class for setup checkers
/// </summary>
public abstract class BaseSetupChecker : ISetupChecker
{
    public abstract string Name { get; }
    public abstract Task<CheckResult> CheckAsync();
    public virtual Task<bool> FixAsync() => Task.FromResult(false);

    protected CheckResult Success(string message, string? details = null)
    {
        return new CheckResult
        {
            Name = Name,
            IsSuccess = true,
            Message = message,
            Details = details,
            Type = GetCheckType()
        };
    }

    protected CheckResult Failure(string message, string? details = null)
    {
        return new CheckResult
        {
            Name = Name,
            IsSuccess = false,
            Message = message,
            Details = details,
            Type = GetCheckType()
        };
    }

    protected abstract CheckType GetCheckType();
}
