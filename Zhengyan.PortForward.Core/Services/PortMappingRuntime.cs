using Zhengyan.PortForward.Core.Models;

namespace Zhengyan.PortForward.Core.Services;

public sealed class PortMappingRuntime
{
    private IForwardedPortAdapter? _forwardedPort;

    public PortMappingRuntime(PortMappingConfig config)
    {
        Config = config;
        State = PortMappingState.Stopped;
    }

    public PortMappingConfig Config { get; }

    public PortMappingState State { get; private set; }

    public string? ErrorMessage { get; private set; }

    public void Start(IForwardedPortAdapter forwardedPort)
    {
        _forwardedPort = forwardedPort;
        _forwardedPort.Start();
        ErrorMessage = null;
        State = PortMappingState.Running;
    }

    public void Stop()
    {
        _forwardedPort?.Stop();
        _forwardedPort = null;
        ErrorMessage = null;
        State = PortMappingState.Stopped;
    }

    public void MarkFailed(string message)
    {
        _forwardedPort = null;
        ErrorMessage = message;
        State = PortMappingState.Failed;
    }
}
