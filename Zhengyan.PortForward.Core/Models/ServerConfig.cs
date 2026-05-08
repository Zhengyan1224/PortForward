namespace Zhengyan.PortForward.Core.Models;

public sealed class ServerConfig
{
    public string Id { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string Host { get; set; } = string.Empty;

    public int SshPort { get; set; } = 22;

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string LocalBindIp { get; set; } = "127.0.0.1";

    public List<PortMappingConfig> PortMappings { get; set; } = [];
}
