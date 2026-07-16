using Zhengyan.PortForward.Core.Services;

namespace Zhengyan.PortForward.Tests;

public sealed class ConfigPathResolverTests
{
    [Fact]
    public void ResolveConfigPath_prefers_explicit_path()
    {
        const string explicitPath = @".\portable\appsettings.json";

        var result = ConfigPathResolver.ResolveConfigPath(
            explicitPath,
            environmentPath: @"D:\env\appsettings.json",
            baseDirectory: @"D:\portable",
            appData: @"C:\Users\demo\AppData\Roaming");

        Assert.Equal(Path.GetFullPath(explicitPath), result);
    }

    [Fact]
    public void ResolveConfigPath_prefers_environment_path_when_explicit_path_is_missing()
    {
        const string environmentPath = @".\env\appsettings.json";

        var result = ConfigPathResolver.ResolveConfigPath(
            explicitPath: null,
            environmentPath,
            baseDirectory: @"D:\portable",
            appData: @"C:\Users\demo\AppData\Roaming");

        Assert.Equal(Path.GetFullPath(environmentPath), result);
    }

    [Fact]
    public void ResolveConfigPath_prefers_portable_config_in_base_directory_over_user_config()
    {
        const string baseDirectory = @"D:\portable";
        const string appData = @"C:\Users\demo\AppData\Roaming";
        var portablePath = Path.GetFullPath(Path.Combine(baseDirectory, "appsettings.json"));
        var userPath = Path.GetFullPath(Path.Combine(appData, "Zhengyan.PortForward", "appsettings.json"));

        var result = ConfigPathResolver.ResolveConfigPath(
            explicitPath: null,
            environmentPath: null,
            baseDirectory,
            appData,
            fileExists: path => string.Equals(path, portablePath, StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(path, userPath, StringComparison.OrdinalIgnoreCase));

        Assert.Equal(portablePath, result);
    }

    [Fact]
    public void ResolveConfigPath_falls_back_to_user_config_when_portable_config_is_missing()
    {
        const string baseDirectory = @"D:\portable";
        const string appData = @"C:\Users\demo\AppData\Roaming";
        var userPath = Path.GetFullPath(Path.Combine(appData, "Zhengyan.PortForward", "appsettings.json"));

        var result = ConfigPathResolver.ResolveConfigPath(
            explicitPath: null,
            environmentPath: null,
            baseDirectory,
            appData,
            fileExists: path => string.Equals(path, userPath, StringComparison.OrdinalIgnoreCase),
            isDirectoryWritable: _ => false);

        Assert.Equal(userPath, result);
    }

    [Fact]
    public void ResolveConfigPath_prefers_legacy_config_directory_over_user_config()
    {
        const string baseDirectory = @"D:\portable";
        const string appData = @"C:\Users\demo\AppData\Roaming";
        var legacyPath = Path.GetFullPath(Path.Combine(baseDirectory, "config", "appsettings.json"));
        var userPath = Path.GetFullPath(Path.Combine(appData, "Zhengyan.PortForward", "appsettings.json"));

        var result = ConfigPathResolver.ResolveConfigPath(
            explicitPath: null,
            environmentPath: null,
            baseDirectory,
            appData,
            fileExists: path => string.Equals(path, legacyPath, StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(path, userPath, StringComparison.OrdinalIgnoreCase),
            isDirectoryWritable: _ => false);

        Assert.Equal(legacyPath, result);
    }

    [Fact]
    public void ResolveConfigPath_uses_portable_path_for_new_config_when_base_directory_is_writable()
    {
        const string baseDirectory = @"D:\portable";
        const string appData = @"C:\Users\demo\AppData\Roaming";
        var portablePath = Path.GetFullPath(Path.Combine(baseDirectory, "appsettings.json"));

        var result = ConfigPathResolver.ResolveConfigPath(
            explicitPath: null,
            environmentPath: null,
            baseDirectory,
            appData,
            fileExists: _ => false,
            isDirectoryWritable: _ => true);

        Assert.Equal(portablePath, result);
    }
}
