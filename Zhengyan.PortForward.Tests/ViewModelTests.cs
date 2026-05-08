using Zhengyan.PortForward.Core.Models;
using Zhengyan.PortForward.Core.Services;
using Zhengyan.PortForward.GUI.ViewModels;

namespace Zhengyan.PortForward.Tests;

public sealed class ViewModelTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly string _configFilePath;

    public ViewModelTests()
    {
        _tempDirectory = Path.Combine(
            Path.GetTempPath(),
            "Zhengyan.PortForward.ViewModelTests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDirectory);
        _configFilePath = Path.Combine(_tempDirectory, "appsettings.json");
    }

    [Fact]
    public async Task LoadAsync_creates_server_tabs_from_saved_config()
    {
        var store = new ConfigStore(_configFilePath);
        await store.SaveAsync(new AppConfig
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
                    LocalBindIp = "127.0.0.1"
                }
            ]
        });

        var viewModel = new MainWindowViewModel(store, CreateService());

        await viewModel.LoadAsync();

        var server = Assert.Single(viewModel.Servers);
        Assert.Equal("测试服务器", server.DisplayName);
    }

    [Fact]
    public void AddServer_creates_new_server_tab()
    {
        var viewModel = new MainWindowViewModel(
            new ConfigStore(_configFilePath),
            CreateService());

        viewModel.AddServer();

        var server = Assert.Single(viewModel.Servers);
        Assert.Equal("127.0.0.1", server.LocalBindIp);
        Assert.Empty(server.PortMappings);
    }

    [Fact]
    public void AddPortMapping_adds_mapping_to_collection_and_config()
    {
        var viewModel = new MainWindowViewModel(
            new ConfigStore(_configFilePath),
            CreateService());
        viewModel.AddServer();
        var server = Assert.Single(viewModel.Servers);

        server.AddPortMapping(new PortMappingConfig
        {
            Id = "mapping-1",
            Name = "web",
            LocalPort = 8080,
            RemoteHost = "127.0.0.1",
            RemotePort = 80
        });

        var mapping = Assert.Single(server.PortMappings);
        Assert.Equal("web", mapping.Name);
        Assert.Single(server.Config.PortMappings);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    private static PortForwardService CreateService()
    {
        return new PortForwardService(new FakeSshClientFactory());
    }

    private sealed class FakeSshClientFactory : ISshClientFactory
    {
        public ISshClientAdapter Create(ServerConfig config)
        {
            return new FakeSshClientAdapter();
        }
    }

    private sealed class FakeSshClientAdapter : ISshClientAdapter
    {
        public bool IsConnected { get; private set; }

        public void Connect()
        {
            IsConnected = true;
        }

        public void Disconnect()
        {
            IsConnected = false;
        }

        public IForwardedPortAdapter CreateForwardedPort(
            string localBindIp,
            uint localPort,
            string remoteHost,
            uint remotePort)
        {
            return new FakeForwardedPortAdapter();
        }
    }

    private sealed class FakeForwardedPortAdapter : IForwardedPortAdapter
    {
        public bool IsStarted { get; private set; }

        public void Start()
        {
            IsStarted = true;
        }

        public void Stop()
        {
            IsStarted = false;
        }
    }
}
