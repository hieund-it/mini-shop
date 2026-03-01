using System.Reflection;

namespace MiniShop.Application;

/// <summary>
/// Provides assembly reference for the Application layer (used for FluentValidation scanning).
/// </summary>
public static class AssemblyReference
{
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}
