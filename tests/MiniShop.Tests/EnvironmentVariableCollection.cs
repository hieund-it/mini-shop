using Xunit;

namespace MiniShop.Tests;

/// <summary>
/// Collection definition for tests that modify environment variables.
/// Disables parallel execution to prevent race conditions when setting/clearing env vars.
/// </summary>
[CollectionDefinition("EnvironmentVariable", DisableParallelization = true)]
public class EnvironmentVariableCollection
{
}
