namespace Zhengyan.PortForward.Core.Services;

public interface ISshClientAdapter
{
    bool IsConnected { get; }

    void Connect();

    void Disconnect();

    IForwardedPortAdapter CreateForwardedPort(
        string localBindIp,
        uint localPort,
        string remoteHost,
        uint remotePort);
}
