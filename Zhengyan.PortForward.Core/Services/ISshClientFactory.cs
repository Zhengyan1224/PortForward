using Zhengyan.PortForward.Core.Models;

namespace Zhengyan.PortForward.Core.Services;

public interface ISshClientFactory
{
    ISshClientAdapter Create(ServerConfig config);
}
