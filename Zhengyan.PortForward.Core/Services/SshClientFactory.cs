using Zhengyan.PortForward.Core.Models;
using Renci.SshNet;

namespace Zhengyan.PortForward.Core.Services;

public sealed class SshClientFactory : ISshClientFactory
{
    public ISshClientAdapter Create(ServerConfig config)
    {
        var client = new SshClient(
            config.Host,
            config.SshPort,
            config.Username,
            config.Password);

        return new SshClientAdapter(client);
    }
}
