using Zhengyan.PortForward.Core.Models;

namespace Zhengyan.PortForward.Core.Services;

public sealed class ServerSession
{
    private readonly ServerConfig _config;
    private readonly ISshClientFactory _clientFactory;
    private readonly Dictionary<string, PortMappingRuntime> _portMappings;
    private ISshClientAdapter? _client;

    public ServerSession(ServerConfig config, ISshClientFactory clientFactory)
    {
        _config = config;
        _clientFactory = clientFactory;
        _portMappings = config.PortMappings.ToDictionary(
            mapping => mapping.Id,
            mapping => new PortMappingRuntime(mapping));
        PortMappings = _portMappings;
    }

    public IReadOnlyDictionary<string, PortMappingRuntime> PortMappings { get; }

    public bool IsConnected => _client?.IsConnected == true;

    public Task StartMappingAsync(
        string mappingId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        SyncMappings();

        var runtime = GetRuntime(mappingId);
        if (runtime.State == PortMappingState.Running)
        {
            return Task.CompletedTask;
        }

        try
        {
            EnsureConnected();
            var forwardedPort = _client!.CreateForwardedPort(
                _config.LocalBindIp,
                runtime.Config.LocalPort,
                runtime.Config.RemoteHost,
                runtime.Config.RemotePort);
            runtime.Start(forwardedPort);
        }
        catch (Exception ex)
        {
            runtime.MarkFailed(ex.Message);
            throw;
        }

        return Task.CompletedTask;
    }

    public Task StopMappingAsync(
        string mappingId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        SyncMappings();

        var runtime = GetRuntime(mappingId);
        runtime.Stop();

        if (PortMappings.Values.All(mapping => mapping.State != PortMappingState.Running))
        {
            Disconnect();
        }

        return Task.CompletedTask;
    }

    public async Task StartAllAsync(CancellationToken cancellationToken = default)
    {
        SyncMappings();
        foreach (var mappingId in _portMappings.Keys.ToArray())
        {
            await StartMappingAsync(mappingId, cancellationToken);
        }
    }

    public async Task StopAllAsync(CancellationToken cancellationToken = default)
    {
        SyncMappings();
        foreach (var mappingId in _portMappings.Keys.ToArray())
        {
            await StopMappingAsync(mappingId, cancellationToken);
        }
    }

    public void SyncMappings()
    {
        foreach (var mapping in _config.PortMappings)
        {
            if (!_portMappings.ContainsKey(mapping.Id))
            {
                _portMappings[mapping.Id] = new PortMappingRuntime(mapping);
            }
        }

        var removedIds = _portMappings.Keys
            .Where(id => _config.PortMappings.All(mapping => mapping.Id != id))
            .ToArray();

        foreach (var removedId in removedIds)
        {
            if (_portMappings[removedId].State != PortMappingState.Running)
            {
                _portMappings.Remove(removedId);
            }
        }
    }

    private PortMappingRuntime GetRuntime(string mappingId)
    {
        if (!_portMappings.TryGetValue(mappingId, out var runtime))
        {
            throw new InvalidOperationException($"找不到映射 {mappingId}");
        }

        return runtime;
    }

    private void EnsureConnected()
    {
        if (_client is null)
        {
            _client = _clientFactory.Create(_config);
        }

        if (!_client.IsConnected)
        {
            _client.Connect();
        }
    }

    private void Disconnect()
    {
        if (_client?.IsConnected == true)
        {
            _client.Disconnect();
        }
    }
}
