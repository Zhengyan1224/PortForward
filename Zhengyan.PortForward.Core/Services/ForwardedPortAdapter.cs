using Renci.SshNet;

namespace Zhengyan.PortForward.Core.Services;

public sealed class ForwardedPortAdapter : IForwardedPortAdapter
{
    private readonly ForwardedPortLocal _forwardedPort;

    public ForwardedPortAdapter(ForwardedPortLocal forwardedPort)
    {
        _forwardedPort = forwardedPort;
    }

    public bool IsStarted => _forwardedPort.IsStarted;

    public void Start()
    {
        _forwardedPort.Start();
    }

    public void Stop()
    {
        if (_forwardedPort.IsStarted)
        {
            _forwardedPort.Stop();
        }
    }
}
