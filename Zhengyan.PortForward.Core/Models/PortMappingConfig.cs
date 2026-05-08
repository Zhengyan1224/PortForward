namespace Zhengyan.PortForward.Core.Models;

public sealed class PortMappingConfig
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public uint LocalPort { get; set; }

    public string RemoteHost { get; set; } = "127.0.0.1";

    public uint RemotePort { get; set; }
}
