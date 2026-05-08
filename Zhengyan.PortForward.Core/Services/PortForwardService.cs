using Zhengyan.PortForward.Core.Models;

namespace Zhengyan.PortForward.Core.Services;

public sealed class PortForwardService
{
    private readonly ISshClientFactory _clientFactory;
    private readonly Dictionary<string, ServerSession> _sessions = [];

    public PortForwardService(ISshClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ServerSession GetOrCreateSession(ServerConfig config)
    {
        if (!_sessions.TryGetValue(config.Id, out var session))
        {
            session = new ServerSession(config, _clientFactory);
            _sessions[config.Id] = session;
        }

        session.SyncMappings();
        return session;
    }

    public async Task StartMappingAsync(
        ServerConfig config,
        string mappingId,
        CancellationToken cancellationToken = default)
    {
        await GetOrCreateSession(config).StartMappingAsync(mappingId, cancellationToken);
    }

    public async Task StopMappingAsync(
        ServerConfig config,
        string mappingId,
        CancellationToken cancellationToken = default)
    {
        await GetOrCreateSession(config).StopMappingAsync(mappingId, cancellationToken);
    }

    public async Task StartAllAsync(
        ServerConfig config,
        CancellationToken cancellationToken = default)
    {
        await GetOrCreateSession(config).StartAllAsync(cancellationToken);
    }

    public async Task StopAllAsync(
        ServerConfig config,
        CancellationToken cancellationToken = default)
    {
        await GetOrCreateSession(config).StopAllAsync(cancellationToken);
    }

    public async Task TestConnectionAsync(
        ServerConfig config,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var client = _clientFactory.Create(config);
        client.Connect();
        client.Disconnect();
        await Task.CompletedTask;
    }

    public void RemoveSession(string serverId)
    {
        _sessions.Remove(serverId);
    }
}
