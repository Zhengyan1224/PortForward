namespace Zhengyan.PortForward.Core.Services;

public static class ConfigPathResolver
{
    public const string EnvironmentVariableName = "ZHENGYAN_PORTFORWARD_CONFIG";

    public static string ResolveConfigPath(string? explicitPath = null)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            return Path.GetFullPath(explicitPath);
        }

        var environmentPath = Environment.GetEnvironmentVariable(EnvironmentVariableName);
        if (!string.IsNullOrWhiteSpace(environmentPath))
        {
            return Path.GetFullPath(environmentPath);
        }

        var defaultPath = GetUserConfigPath();
        var legacyPath = GetLegacyBaseDirectoryConfigPath();

        if (!File.Exists(defaultPath) && File.Exists(legacyPath))
        {
            return legacyPath;
        }

        return defaultPath;
    }

    public static string GetUserConfigPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (string.IsNullOrWhiteSpace(appData))
        {
            appData = AppContext.BaseDirectory;
        }

        return Path.Combine(appData, "Zhengyan.PortForward", "appsettings.json");
    }

    public static string GetLegacyBaseDirectoryConfigPath()
    {
        return Path.Combine(AppContext.BaseDirectory, "config", "appsettings.json");
    }
}
