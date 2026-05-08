using Zhengyan.PortForward.Core.Models;
using Zhengyan.PortForward.Core.Services;

namespace Zhengyan.PortForward.Tests;

public sealed class ConfigStoreTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly string _configFilePath;

    public ConfigStoreTests()
    {
        _tempDirectory = Path.Combine(
            Path.GetTempPath(),
            "Zhengyan.PortForward.Tests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDirectory);
        _configFilePath = Path.Combine(_tempDirectory, "appsettings.json");
    }

    [Fact]
    public async Task LoadAsync_returns_empty_config_when_file_is_missing()
    {
        var store = new ConfigStore(_configFilePath);

        var config = await store.LoadAsync();

        Assert.NotNull(config);
        Assert.Empty(config.Servers);
    }

    [Fact]
    public async Task SaveAsync_persists_servers_and_port_mappings()
    {
        var store = new ConfigStore(_configFilePath);
        var config = new AppConfig
        {
            Servers =
            [
                new ServerConfig
                {
                    Id = "server-1",
                    DisplayName = "测试服务器",
                    Host = "example.com",
                    SshPort = 22,
                    Username = "demo",
                    Password = "secret",
                    LocalBindIp = "127.0.0.1",
                    PortMappings =
                    [
                        new PortMappingConfig
                        {
                            Id = "mapping-1",
                            Name = "web",
                            LocalPort = 8080,
                            RemoteHost = "127.0.0.1",
                            RemotePort = 80
                        }
                    ]
                }
            ]
        };

        await store.SaveAsync(config);
        var loaded = await store.LoadAsync();

        var server = Assert.Single(loaded.Servers);
        Assert.Equal("测试服务器", server.DisplayName);
        Assert.Equal("example.com", server.Host);

        var mapping = Assert.Single(server.PortMappings);
        Assert.Equal("web", mapping.Name);
        Assert.Equal<uint>(8080, mapping.LocalPort);
        Assert.Equal<uint>(80, mapping.RemotePort);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }
}
