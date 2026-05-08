using Zhengyan.PortForward.Core.Models;
using Zhengyan.PortForward.Core.Services;

namespace Zhengyan.PortForward.Tests;

public sealed class ServerSessionTests
{
    [Fact]
    public async Task StartMappingAsync_connects_client_and_marks_mapping_running()
    {
        var factory = new FakeSshClientFactory();
        var session = CreateSession(factory);

        await session.StartMappingAsync("mapping-1");

        Assert.True(session.IsConnected);
        Assert.Equal(1, factory.Client.ConnectCalls);
        Assert.Equal(PortMappingState.Running, session.PortMappings["mapping-1"].State);
    }

    [Fact]
    public async Task StopMappingAsync_disconnects_when_last_mapping_stops()
    {
        var factory = new FakeSshClientFactory();
        var session = CreateSession(factory);
        await session.StartMappingAsync("mapping-1");

        await session.StopMappingAsync("mapping-1");

        Assert.False(session.IsConnected);
        Assert.Equal(1, factory.Client.DisconnectCalls);
        Assert.Equal(PortMappingState.Stopped, session.PortMappings["mapping-1"].State);
    }

    [Fact]
    public async Task StartAllAsync_starts_all_mappings()
    {
        var factory = new FakeSshClientFactory();
        var session = CreateSession(factory);

        await session.StartAllAsync();

        Assert.All(session.PortMappings.Values, mapping =>
            Assert.Equal(PortMappingState.Running, mapping.State));
    }

    [Fact]
    public async Task StopAllAsync_stops_all_mappings_and_disconnects_once()
    {
        var factory = new FakeSshClientFactory();
        var session = CreateSession(factory);
        await session.StartAllAsync();

        await session.StopAllAsync();

        Assert.False(session.IsConnected);
        Assert.Equal(1, factory.Client.DisconnectCalls);
        Assert.All(session.PortMappings.Values, mapping =>
            Assert.Equal(PortMappingState.Stopped, mapping.State));
    }

    private static ServerSession CreateSession(FakeSshClientFactory factory)
    {
        var config = new ServerConfig
        {
            Id = "server-1",
            DisplayName = "测试服务器",
            Host = "example.com",
            SshPort = 22,
            Username = "demo",
            Password = "secret",
            LocalBindIp = "127.0.0.1",
            PortMappings =
            [
                new PortMappingConfig
                {
                    Id = "mapping-1",
                    Name = "web",
                    LocalPort = 8080,
                    RemoteHost = "127.0.0.1",
                    RemotePort = 80
                },
                new PortMappingConfig
                {
                    Id = "mapping-2",
                    Name = "ssh",
                    LocalPort = 8022,
                    RemoteHost = "127.0.0.1",
                    RemotePort = 22
                }
            ]
        };

        return new ServerSession(config, factory);
    }

    private sealed class FakeSshClientFactory : ISshClientFactory
    {
        public FakeSshClient Client { get; } = new();

        public ISshClientAdapter Create(ServerConfig config)
        {
            return Client;
        }
    }

    private sealed class FakeSshClient : ISshClientAdapter
    {
        public int ConnectCalls { get; private set; }

        public int DisconnectCalls { get; private set; }

        public bool IsConnected { get; private set; }

        public void Connect()
        {
            ConnectCalls++;
            IsConnected = true;
        }

        public void Disconnect()
        {
            DisconnectCalls++;
            IsConnected = false;
        }

        public IForwardedPortAdapter CreateForwardedPort(
            string localBindIp,
            uint localPort,
            string remoteHost,
            uint remotePort)
        {
            return new FakeForwardedPort();
        }
    }

    private sealed class FakeForwardedPort : IForwardedPortAdapter
    {
        public bool IsStarted { get; private set; }

        public void Start()
        {
            IsStarted = true;
        }

        public void Stop()
        {
            IsStarted = false;
        }
    }
}
