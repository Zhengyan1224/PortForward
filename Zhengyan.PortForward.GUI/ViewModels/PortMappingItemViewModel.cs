using Avalonia.Media;
using Zhengyan.PortForward.Core.Models;

namespace Zhengyan.PortForward.GUI.ViewModels;

public sealed class PortMappingItemViewModel : ViewModelBase
{
    private static readonly IBrush NeutralBrush = Brush.Parse("#94A3B8");
    private static readonly IBrush NeutralSurfaceBrush = Brush.Parse("#EEF2F7");
    private static readonly IBrush SuccessBrush = Brush.Parse("#15803D");
    private static readonly IBrush SuccessSurfaceBrush = Brush.Parse("#DCFCE7");
    private static readonly IBrush ErrorBrush = Brush.Parse("#DC2626");
    private static readonly IBrush ErrorSurfaceBrush = Brush.Parse("#FEE2E2");
    private string? _errorMessage;
    private PortMappingState _state = PortMappingState.Stopped;

    public PortMappingItemViewModel(
        ServerTabViewModel owner,
        PortMappingConfig config)
    {
        Owner = owner;
        Config = config;
    }

    public ServerTabViewModel Owner { get; }

    public PortMappingConfig Config { get; }

    public string Id => Config.Id;

    public string Name
    {
        get => Config.Name;
        set
        {
            if (Config.Name != value)
            {
                Config.Name = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SummaryText));
            }
        }
    }

    public uint LocalPort
    {
        get => Config.LocalPort;
        set
        {
            if (Config.LocalPort != value)
            {
                Config.LocalPort = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SummaryText));
            }
        }
    }

    public string LocalPortText
    {
        get => LocalPort.ToString();
        set
        {
            if (uint.TryParse(value, out var parsed))
            {
                LocalPort = parsed;
                OnPropertyChanged();
            }
        }
    }

    public string RemoteHost
    {
        get => Config.RemoteHost;
        set
        {
            if (Config.RemoteHost != value)
            {
                Config.RemoteHost = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SummaryText));
            }
        }
    }

    public uint RemotePort
    {
        get => Config.RemotePort;
        set
        {
            if (Config.RemotePort != value)
            {
                Config.RemotePort = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SummaryText));
            }
        }
    }

    public string RemotePortText
    {
        get => RemotePort.ToString();
        set
        {
            if (uint.TryParse(value, out var parsed))
            {
                RemotePort = parsed;
                OnPropertyChanged();
            }
        }
    }

    public PortMappingState State
    {
        get => _state;
        private set
        {
            if (SetProperty(ref _state, value))
            {
                OnPropertyChanged(nameof(StateText));
                OnPropertyChanged(nameof(IsRunning));
                OnPropertyChanged(nameof(HasError));
                OnPropertyChanged(nameof(StatusBrush));
                OnPropertyChanged(nameof(StatusSurfaceBrush));
                OnPropertyChanged(nameof(AccentBrush));
            }
        }
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool IsRunning => State == PortMappingState.Running;

    public bool HasError => State == PortMappingState.Failed && !string.IsNullOrWhiteSpace(ErrorMessage);

    public string StateText => State switch
    {
        PortMappingState.Running => "运行中",
        PortMappingState.Failed => "启动失败",
        _ => "未启动"
    };

    public string SummaryText =>
        $"本地 {Owner.LocalBindIp}:{LocalPort}  ->  远程 {RemoteHost}:{RemotePort}";

    public IBrush StatusBrush =>
        State == PortMappingState.Running ? SuccessBrush :
        State == PortMappingState.Failed ? ErrorBrush :
        NeutralBrush;

    public IBrush StatusSurfaceBrush =>
        State == PortMappingState.Running ? SuccessSurfaceBrush :
        State == PortMappingState.Failed ? ErrorSurfaceBrush :
        NeutralSurfaceBrush;

    public IBrush AccentBrush =>
        State == PortMappingState.Running ? SuccessBrush :
        State == PortMappingState.Failed ? ErrorBrush :
        Brush.Parse("#CBD5E1");

    public void UpdateState(PortMappingState state, string? errorMessage)
    {
        State = state;
        ErrorMessage = errorMessage;
    }
}
