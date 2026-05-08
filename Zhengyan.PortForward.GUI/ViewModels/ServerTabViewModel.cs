using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Avalonia.Media;
using Zhengyan.PortForward.Core.Models;
using Zhengyan.PortForward.Core.Services;

namespace Zhengyan.PortForward.GUI.ViewModels;

public sealed class ServerTabViewModel : ViewModelBase
{
    private static readonly IBrush NeutralBrush = Brush.Parse("#94A3B8");
    private static readonly IBrush NeutralSurfaceBrush = Brush.Parse("#E8EEF5");
    private static readonly IBrush InfoBrush = Brush.Parse("#2563EB");
    private static readonly IBrush InfoSurfaceBrush = Brush.Parse("#DBEAFE");
    private static readonly IBrush SuccessBrush = Brush.Parse("#15803D");
    private static readonly IBrush SuccessSurfaceBrush = Brush.Parse("#DCFCE7");
    private static readonly IBrush ErrorBrush = Brush.Parse("#DC2626");
    private static readonly IBrush ErrorSurfaceBrush = Brush.Parse("#FEE2E2");
    private readonly PortForwardService _portForwardService;
    private string? _statusMessage;

    public ServerTabViewModel(ServerConfig config, PortForwardService portForwardService)
    {
        Config = config;
        _portForwardService = portForwardService;
        PortMappings = new ObservableCollection<PortMappingItemViewModel>(
            config.PortMappings.Select(mapping => new PortMappingItemViewModel(this, mapping)));
        PortMappings.CollectionChanged += OnMappingsCollectionChanged;

        foreach (var mapping in PortMappings)
        {
            mapping.PropertyChanged += OnMappingPropertyChanged;
        }
    }

    public ServerConfig Config { get; }

    public ObservableCollection<PortMappingItemViewModel> PortMappings { get; }

    public bool HasMappings => PortMappings.Count > 0;

    public bool NoMappings => !HasMappings;

    public int RunningMappingsCount => PortMappings.Count(mapping => mapping.IsRunning);

    public bool HasFailedMappings => PortMappings.Any(mapping => mapping.State == PortMappingState.Failed);

    public string ServerStatusText
    {
        get
        {
            if (HasFailedMappings)
            {
                return "异常";
            }

            if (RunningMappingsCount > 0)
            {
                return "运行中";
            }

            if (IsConfigured)
            {
                return "已配置";
            }

            return "未配置";
        }
    }

    public IBrush ServerStatusBrush =>
        HasFailedMappings ? ErrorBrush :
        RunningMappingsCount > 0 ? SuccessBrush :
        IsConfigured ? InfoBrush :
        NeutralBrush;

    public IBrush ServerStatusSurfaceBrush =>
        HasFailedMappings ? ErrorSurfaceBrush :
        RunningMappingsCount > 0 ? SuccessSurfaceBrush :
        IsConfigured ? InfoSurfaceBrush :
        NeutralSurfaceBrush;

    public string ServerSubtitle =>
        string.IsNullOrWhiteSpace(Host)
            ? "尚未填写服务器地址"
            : $"{Username}@{Host}:{SshPort}";

    private bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Host) &&
        !string.IsNullOrWhiteSpace(Username);

    public string DisplayName
    {
        get => Config.DisplayName;
        set
        {
            if (Config.DisplayName != value)
            {
                Config.DisplayName = value;
                OnPropertyChanged();
                NotifyPresentationChanged();
            }
        }
    }

    public string Host
    {
        get => Config.Host;
        set
        {
            if (Config.Host != value)
            {
                Config.Host = value;
                OnPropertyChanged();
                NotifyPresentationChanged();
            }
        }
    }

    public int SshPort
    {
        get => Config.SshPort;
        set
        {
            if (Config.SshPort != value)
            {
                Config.SshPort = value;
                OnPropertyChanged();
                NotifyPresentationChanged();
            }
        }
    }

    public string SshPortText
    {
        get => SshPort.ToString();
        set
        {
            if (int.TryParse(value, out var parsed))
            {
                SshPort = parsed;
                OnPropertyChanged();
            }
        }
    }

    public string Username
    {
        get => Config.Username;
        set
        {
            if (Config.Username != value)
            {
                Config.Username = value;
                OnPropertyChanged();
                NotifyPresentationChanged();
            }
        }
    }

    public string Password
    {
        get => Config.Password;
        set
        {
            if (Config.Password != value)
            {
                Config.Password = value;
                OnPropertyChanged();
                NotifyPresentationChanged();
            }
        }
    }

    public string LocalBindIp
    {
        get => Config.LocalBindIp;
        set
        {
            if (Config.LocalBindIp != value)
            {
                Config.LocalBindIp = value;
                OnPropertyChanged();
                NotifyPresentationChanged();
            }
        }
    }

    public string? StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public void AddPortMapping(PortMappingConfig config)
    {
        Config.PortMappings.Add(config);
        var item = new PortMappingItemViewModel(this, config);
        item.PropertyChanged += OnMappingPropertyChanged;
        PortMappings.Add(item);
        NotifyPresentationChanged();
    }

    public void AddEmptyPortMapping()
    {
        AddPortMapping(new PortMappingConfig
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = $"映射 {PortMappings.Count + 1}",
            LocalPort = 0,
            RemoteHost = "127.0.0.1",
            RemotePort = 0
        });
    }

    public void RemovePortMapping(PortMappingItemViewModel mapping)
    {
        mapping.PropertyChanged -= OnMappingPropertyChanged;
        Config.PortMappings.Remove(mapping.Config);
        PortMappings.Remove(mapping);
        NotifyPresentationChanged();
    }

    public async Task StartMappingAsync(PortMappingItemViewModel mapping)
    {
        await _portForwardService.StartMappingAsync(Config, mapping.Id);
        RefreshStates();
    }

    public async Task StopMappingAsync(PortMappingItemViewModel mapping)
    {
        await _portForwardService.StopMappingAsync(Config, mapping.Id);
        RefreshStates();
    }

    public async Task StartAllAsync()
    {
        await _portForwardService.StartAllAsync(Config);
        RefreshStates();
    }

    public async Task StopAllAsync()
    {
        await _portForwardService.StopAllAsync(Config);
        RefreshStates();
    }

    public async Task TestConnectionAsync()
    {
        try
        {
            await _portForwardService.TestConnectionAsync(Config);
            StatusMessage = "连接成功";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }

        NotifyPresentationChanged();
    }

    public void RefreshStates()
    {
        var session = _portForwardService.GetOrCreateSession(Config);
        foreach (var mapping in PortMappings)
        {
            if (session.PortMappings.TryGetValue(mapping.Id, out var runtime))
            {
                mapping.UpdateState(runtime.State, runtime.ErrorMessage);
            }
        }

        NotifyPresentationChanged();
    }

    private void OnMappingsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        NotifyPresentationChanged();
    }

    private void OnMappingPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        NotifyPresentationChanged();
    }

    private void NotifyPresentationChanged()
    {
        OnPropertyChanged(nameof(HasMappings));
        OnPropertyChanged(nameof(NoMappings));
        OnPropertyChanged(nameof(RunningMappingsCount));
        OnPropertyChanged(nameof(HasFailedMappings));
        OnPropertyChanged(nameof(ServerStatusText));
        OnPropertyChanged(nameof(ServerStatusBrush));
        OnPropertyChanged(nameof(ServerStatusSurfaceBrush));
        OnPropertyChanged(nameof(ServerSubtitle));
    }
}
