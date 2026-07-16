namespace Zhengyan.PortForward.Core.Services;

public static class ConfigPathResolver
{
    public const string EnvironmentVariableName = "ZHENGYAN_PORTFORWARD_CONFIG";

    public static string ResolveConfigPath(string? explicitPath = null)
    {
        return ResolveConfigPath(
            explicitPath,
            Environment.GetEnvironmentVariable(EnvironmentVariableName),
            AppContext.BaseDirectory,
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
    }

    internal static string ResolveConfigPath(
        string? explicitPath,
        string? environmentPath,
        string baseDirectory,
        string? appData,
        Func<string, bool>? fileExists = null,
        Func<string, bool>? isDirectoryWritable = null)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            return Path.GetFullPath(explicitPath);
        }

        if (!string.IsNullOrWhiteSpace(environmentPath))
        {
            return Path.GetFullPath(environmentPath);
        }

        fileExists ??= File.Exists;

        var portablePath = GetBaseDirectoryConfigPath(baseDirectory);
        if (fileExists(portablePath))
        {
            return portablePath;
        }

        var legacyPath = GetLegacyBaseDirectoryConfigPath(baseDirectory);
        if (fileExists(legacyPath))
        {
            return legacyPath;
        }

        var userPath = GetUserConfigPath(appData, baseDirectory);
        if (fileExists(userPath))
        {
            return userPath;
        }

        isDirectoryWritable ??= IsDirectoryWritable;
        if (isDirectoryWritable(baseDirectory))
        {
            return portablePath;
        }

        return userPath;
    }

    public static string GetUserConfigPath()
    {
        return GetUserConfigPath(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            AppContext.BaseDirectory);
    }

    internal static string GetUserConfigPath(string? appData, string baseDirectory)
    {
        if (string.IsNullOrWhiteSpace(appData))
        {
            appData = baseDirectory;
        }

        return Path.Combine(appData, "Zhengyan.PortForward", "appsettings.json");
    }

    public static string GetBaseDirectoryConfigPath()
    {
        return GetBaseDirectoryConfigPath(AppContext.BaseDirectory);
    }

    internal static string GetBaseDirectoryConfigPath(string baseDirectory)
    {
        return Path.Combine(baseDirectory, "appsettings.json");
    }

    public static string GetLegacyBaseDirectoryConfigPath()
    {
        return GetLegacyBaseDirectoryConfigPath(AppContext.BaseDirectory);
    }

    internal static string GetLegacyBaseDirectoryConfigPath(string baseDirectory)
    {
        return Path.Combine(baseDirectory, "config", "appsettings.json");
    }

    internal static bool IsDirectoryWritable(string directoryPath)
    {
        try
        {
            Directory.CreateDirectory(directoryPath);

            var probeFilePath = Path.Combine(
                directoryPath,
                $".config-write-test-{Guid.NewGuid():N}.tmp");

            using (File.Create(probeFilePath))
            {
            }

            File.Delete(probeFilePath);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
