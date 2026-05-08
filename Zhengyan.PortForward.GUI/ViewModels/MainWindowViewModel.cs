using System.Collections.ObjectModel;
using System.ComponentModel;
using Zhengyan.PortForward.Core.Models;
using Zhengyan.PortForward.Core.Services;

namespace Zhengyan.PortForward.GUI.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly ConfigStore _configStore;
    private readonly PortForwardService _portForwardService;

    public MainWindowViewModel(
        ConfigStore configStore,
        PortForwardService portForwardService)
    {
        _configStore = configStore;
        _portForwardService = portForwardService;
    }

    public ObservableCollection<ServerTabViewModel> Servers { get; } = [];

    public bool HasServers => Servers.Count > 0;

    public bool NoServers => !HasServers;

    public int ServerCount => Servers.Count;

    public int MappingCount => Servers.Sum(server => server.PortMappings.Count);

    public int RunningMappingsCount => Servers.Sum(server => server.RunningMappingsCount);

    public async Task LoadAsync()
    {
        foreach (var server in Servers)
        {
            server.PropertyChanged -= OnServerPropertyChanged;
        }

        Servers.Clear();

        var config = await _configStore.LoadAsync();
        foreach (var server in config.Servers)
        {
            AttachServer(new ServerTabViewModel(server, _portForwardService));
        }

        RefreshOverview();
    }

    public void AddServer()
    {
        var config = new ServerConfig
        {
            Id = Guid.NewGuid().ToString("N"),
            DisplayName = "新服务器",
            Host = string.Empty,
            SshPort = 22,
            Username = string.Empty,
            Password = string.Empty,
            LocalBindIp = "127.0.0.1"
        };

        AttachServer(new ServerTabViewModel(config, _portForwardService));
    }

    public void RemoveServer(ServerTabViewModel server)
    {
        _portForwardService.RemoveSession(server.Config.Id);
        server.PropertyChanged -= OnServerPropertyChanged;
        Servers.Remove(server);
        RefreshOverview();
    }

    public async Task SaveAsync()
    {
        var config = new AppConfig
        {
            Servers = Servers.Select(server => server.Config).ToList()
        };

        await _configStore.SaveAsync(config);
    }

    public async Task StopAllSessionsAsync()
    {
        foreach (var server in Servers)
        {
            await server.StopAllAsync();
        }
    }

    private void AttachServer(ServerTabViewModel server)
    {
        server.PropertyChanged += OnServerPropertyChanged;
        Servers.Add(server);
        RefreshOverview();
    }

    private void OnServerPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        RefreshOverview();
    }

    private void RefreshOverview()
    {
        OnPropertyChanged(nameof(HasServers));
        OnPropertyChanged(nameof(NoServers));
        OnPropertyChanged(nameof(ServerCount));
        OnPropertyChanged(nameof(MappingCount));
        OnPropertyChanged(nameof(RunningMappingsCount));
    }
}
