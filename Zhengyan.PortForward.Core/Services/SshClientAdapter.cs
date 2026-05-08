using Renci.SshNet;
using Renci.SshNet.Common;

namespace Zhengyan.PortForward.Core.Services;

public sealed class SshClientAdapter : ISshClientAdapter
{
    private readonly SshClient _client;

    public SshClientAdapter(SshClient client)
    {
        _client = client;
    }

    public bool IsConnected => _client.IsConnected;

    public void Connect()
    {
        _client.Connect();
    }

    public void Disconnect()
    {
        if (_client.IsConnected)
        {
            foreach (var port in _client.ForwardedPorts.OfType<ForwardedPort>())
            {
                if (port.IsStarted)
                {
                    port.Stop();
                }
            }

            _client.Disconnect();
        }
    }

    public IForwardedPortAdapter CreateForwardedPort(
        string localBindIp,
        uint localPort,
        string remoteHost,
        uint remotePort)
    {
        var port = new ForwardedPortLocal(localBindIp, localPort, remoteHost, remotePort);
        _client.AddForwardedPort(port);
        return new ForwardedPortAdapter(port);
    }
}
