namespace MiniShop.Setup;

/// <summary>
/// Helper class for resolving MiniShop project paths
/// </summary>
public static class PathHelper
{
    /// <summary>
    /// Gets the absolute path to the MiniShop.Presentation project directory.
    /// Assumes the Setup executable is in: src/MiniShop.Setup/bin/Debug/net8.0/
    /// and navigates up to find: src/MiniShop.Presentation/
    /// </summary>
    /// <returns>Full path to MiniShop.Presentation directory</returns>
    public static string GetMiniShopPresentationProjectPath()
    {
        // AppContext.BaseDirectory = src/MiniShop.Setup/bin/Debug/net8.0/
        // Go up 4 levels to reach src folder, then into MiniShop.Presentation
        var projectPath = Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "MiniShop.Presentation"
        );

        return Path.GetFullPath(projectPath);
    }

    /// <summary>
    /// Validates that the MiniShop.Presentation project directory exists
    /// </summary>
    /// <returns>True if directory exists, false otherwise</returns>
    public static bool ValidateMiniShopPresentationProjectExists()
    {
        var path = GetMiniShopPresentationProjectPath();
        return Directory.Exists(path);
    }
}
