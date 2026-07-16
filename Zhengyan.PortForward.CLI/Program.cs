using Zhengyan.PortForward.Core.Models;
using Zhengyan.PortForward.Core.Services;

namespace Zhengyan.PortForward.CLI;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            var parsed = ParsedCommand.Parse(args);
            if (parsed.ShowHelp || string.Equals(parsed.Command, "help", StringComparison.OrdinalIgnoreCase))
            {
                PrintHelp();
                return 0;
            }

            var configPath = ConfigPathResolver.ResolveConfigPath(parsed.ConfigPath);
            var store = new ConfigStore(configPath);

            return parsed.Command.ToLowerInvariant() switch
            {
                "config-path" => PrintConfigPath(configPath),
                "init" => await InitAsync(store, parsed.Arguments),
                "list" => await ListAsync(store),
                "test" => await TestAsync(store, parsed.Arguments),
                "start" => await StartAsync(store, parsed.Arguments),
                "add-server" => await AddServerAsync(store, parsed.Arguments),
                "add-mapping" => await AddMappingAsync(store, parsed.Arguments),
                _ => UnknownCommand(parsed.Command)
            };
        }
        catch (CliException ex)
        {
            Console.Error.WriteLine(ex.Message);
            Console.Error.WriteLine("Run 'Zhengyan.PortForward.CLI help' for usage.");
            return 2;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    private static int PrintConfigPath(string configPath)
    {
        Console.WriteLine(configPath);
        return 0;
    }

    private static async Task<int> InitAsync(ConfigStore store, List<string> arguments)
    {
        var force = TakeFlag(arguments, "--force");
        EnsureNoExtraArguments(arguments);

        if (File.Exists(store.FilePath) && !force)
        {
            throw new CliException($"Config already exists: {store.FilePath}. Use --force to overwrite it.");
        }

        await store.SaveAsync(new AppConfig());
        Console.WriteLine($"Config written: {store.FilePath}");
        return 0;
    }

    private static async Task<int> ListAsync(ConfigStore store)
    {
        var config = await store.LoadAsync();

        Console.WriteLine($"Config: {store.FilePath}");
        if (config.Servers.Count == 0)
        {
            Console.WriteLine("No servers configured.");
            return 0;
        }

        foreach (var server in config.Servers)
        {
            Console.WriteLine();
            Console.WriteLine($"{server.Id}  {server.DisplayName}");
            Console.WriteLine($"  ssh: {server.Username}@{server.Host}:{server.SshPort}");
            Console.WriteLine($"  bind: {server.LocalBindIp}");

            if (server.PortMappings.Count == 0)
            {
                Console.WriteLine("  mappings: none");
                continue;
            }

            foreach (var mapping in server.PortMappings)
            {
                Console.WriteLine(
                    $"  {mapping.Id}  {mapping.Name}  {server.LocalBindIp}:{mapping.LocalPort} -> {mapping.RemoteHost}:{mapping.RemotePort}");
            }
        }

        return 0;
    }

    private static async Task<int> TestAsync(ConfigStore store, List<string> arguments)
    {
        var serverSelector = TakeOption(arguments, "--server", "-s");
        EnsureNoExtraArguments(arguments);

        var config = await store.LoadAsync();
        var servers = SelectServers(config, serverSelector);
        if (servers.Count == 0)
        {
            throw new CliException("No servers selected.");
        }

        var service = new PortForwardService(new SshClientFactory());
        var failed = false;

        foreach (var server in servers)
        {
            try
            {
                await service.TestConnectionAsync(server);
                Console.WriteLine($"OK    {DescribeServer(server)}");
            }
            catch (Exception ex)
            {
                failed = true;
                Console.Error.WriteLine($"FAIL  {DescribeServer(server)}  {ex.Message}");
            }
        }

        return failed ? 1 : 0;
    }

    private static async Task<int> StartAsync(ConfigStore store, List<string> arguments)
    {
        var serverSelector = TakeOption(arguments, "--server", "-s");
        var mappingSelector = TakeOption(arguments, "--mapping", "-m");
        EnsureNoExtraArguments(arguments);

        var config = await store.LoadAsync();
        var servers = SelectServers(config, serverSelector);
        if (servers.Count == 0)
        {
            throw new CliException("No servers selected.");
        }

        var selections = new List<MappingSelection>();
        foreach (var server in servers)
        {
            foreach (var mapping in SelectMappings(server, mappingSelector))
            {
                selections.Add(new MappingSelection(server, mapping));
            }
        }

        if (selections.Count == 0)
        {
            throw new CliException("No mappings selected.");
        }

        var service = new PortForwardService(new SshClientFactory());
        var started = new List<MappingSelection>();
        var failed = false;

        foreach (var selection in selections)
        {
            try
            {
                await service.StartMappingAsync(selection.Server, selection.Mapping.Id);
                started.Add(selection);
                Console.WriteLine($"START {DescribeMapping(selection)}");
            }
            catch (Exception ex)
            {
                failed = true;
                Console.Error.WriteLine($"FAIL  {DescribeMapping(selection)}  {ex.Message}");
            }
        }

        if (started.Count == 0)
        {
            return 1;
        }

        Console.WriteLine("Forwarding is active. Press Ctrl+C to stop.");

        using var shutdown = new CancellationTokenSource();
        ConsoleCancelEventHandler cancelHandler = (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            shutdown.Cancel();
        };

        Console.CancelKeyPress += cancelHandler;
        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, shutdown.Token);
        }
        catch (TaskCanceledException)
        {
        }
        finally
        {
            Console.CancelKeyPress -= cancelHandler;
            foreach (var selection in started.AsEnumerable().Reverse())
            {
                try
                {
                    await service.StopMappingAsync(selection.Server, selection.Mapping.Id);
                    Console.WriteLine($"STOP  {DescribeMapping(selection)}");
                }
                catch (Exception ex)
                {
                    failed = true;
                    Console.Error.WriteLine($"FAIL  stop {DescribeMapping(selection)}  {ex.Message}");
                }
            }
        }

        return failed ? 1 : 0;
    }

    private static async Task<int> AddServerAsync(ConfigStore store, List<string> arguments)
    {
        var name = RequireOption(arguments, "--name");
        var host = RequireOption(arguments, "--host");
        var username = TakeOption(arguments, "--username", "--user") ?? string.Empty;
        var password = TakeOption(arguments, "--password") ?? string.Empty;
        var sshPort = TakeIntOption(arguments, 22, "--ssh-port");
        var localBindIp = TakeOption(arguments, "--bind") ?? "127.0.0.1";
        EnsureNoExtraArguments(arguments);

        if (sshPort is < 1 or > 65535)
        {
            throw new CliException("--ssh-port must be between 1 and 65535.");
        }

        var config = await store.LoadAsync();
        var server = new ServerConfig
        {
            Id = Guid.NewGuid().ToString("N"),
            DisplayName = name,
            Host = host,
            SshPort = sshPort,
            Username = username,
            Password = password,
            LocalBindIp = localBindIp
        };

        config.Servers.Add(server);
        await store.SaveAsync(config);

        Console.WriteLine($"Server added: {server.Id}");
        return 0;
    }

    private static async Task<int> AddMappingAsync(ConfigStore store, List<string> arguments)
    {
        var serverSelector = RequireOption(arguments, "--server", "-s");
        var name = RequireOption(arguments, "--name");
        var localPort = TakeUIntOption(arguments, "--local-port");
        var remoteHost = TakeOption(arguments, "--remote-host") ?? "127.0.0.1";
        var remotePort = TakeUIntOption(arguments, "--remote-port");
        EnsureNoExtraArguments(arguments);

        var config = await store.LoadAsync();
        var server = FindServer(config, serverSelector);
        var mapping = new PortMappingConfig
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = name,
            LocalPort = localPort,
            RemoteHost = remoteHost,
            RemotePort = remotePort
        };

        server.PortMappings.Add(mapping);
        await store.SaveAsync(config);

        Console.WriteLine($"Mapping added: {mapping.Id}");
        return 0;
    }

    private static IReadOnlyList<ServerConfig> SelectServers(AppConfig config, string? selector)
    {
        if (string.IsNullOrWhiteSpace(selector))
        {
            return config.Servers;
        }

        return [FindServer(config, selector)];
    }

    private static IReadOnlyList<PortMappingConfig> SelectMappings(ServerConfig server, string? selector)
    {
        if (string.IsNullOrWhiteSpace(selector))
        {
            return server.PortMappings;
        }

        var matches = server.PortMappings
            .Where(mapping =>
                string.Equals(mapping.Id, selector, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(mapping.Name, selector, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return matches.Count switch
        {
            1 => matches,
            0 => throw new CliException($"Mapping not found on server '{server.DisplayName}': {selector}"),
            _ => throw new CliException($"Multiple mappings match '{selector}' on server '{server.DisplayName}'. Use the mapping id.")
        };
    }

    private static ServerConfig FindServer(AppConfig config, string selector)
    {
        var matches = config.Servers
            .Where(server =>
                string.Equals(server.Id, selector, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(server.DisplayName, selector, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return matches.Count switch
        {
            1 => matches[0],
            0 => throw new CliException($"Server not found: {selector}"),
            _ => throw new CliException($"Multiple servers match '{selector}'. Use the server id.")
        };
    }

    private static string DescribeServer(ServerConfig server)
    {
        return $"{server.Id} {server.DisplayName} {server.Username}@{server.Host}:{server.SshPort}";
    }

    private static string DescribeMapping(MappingSelection selection)
    {
        return $"{selection.Server.DisplayName}/{selection.Mapping.Name} {selection.Server.LocalBindIp}:{selection.Mapping.LocalPort}->{selection.Mapping.RemoteHost}:{selection.Mapping.RemotePort}";
    }

    private static int UnknownCommand(string command)
    {
        Console.Error.WriteLine($"Unknown command: {command}");
        Console.Error.WriteLine("Run 'Zhengyan.PortForward.CLI help' for usage.");
        return 2;
    }

    private static string RequireOption(List<string> arguments, params string[] names)
    {
        return TakeOption(arguments, names) ??
            throw new CliException($"Missing required option: {names[0]}");
    }

    private static int TakeIntOption(List<string> arguments, int defaultValue, params string[] names)
    {
        var value = TakeOption(arguments, names);
        if (value is null)
        {
            return defaultValue;
        }

        return int.TryParse(value, out var parsed)
            ? parsed
            : throw new CliException($"{names[0]} must be an integer.");
    }

    private static uint TakeUIntOption(List<string> arguments, params string[] names)
    {
        var value = RequireOption(arguments, names);
        return uint.TryParse(value, out var parsed) && parsed is >= 1 and <= 65535
            ? parsed
            : throw new CliException($"{names[0]} must be between 1 and 65535.");
    }

    private static string? TakeOption(List<string> arguments, params string[] names)
    {
        for (var i = 0; i < arguments.Count; i++)
        {
            var argument = arguments[i];
            foreach (var name in names)
            {
                if (string.Equals(argument, name, StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 >= arguments.Count)
                    {
                        throw new CliException($"Missing value for option: {name}");
                    }

                    var value = arguments[i + 1];
                    arguments.RemoveRange(i, 2);
                    return value;
                }

                var prefix = name + "=";
                if (argument.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    var value = argument[prefix.Length..];
                    arguments.RemoveAt(i);
                    return value;
                }
            }
        }

        return null;
    }

    private static bool TakeFlag(List<string> arguments, string name)
    {
        var index = arguments.FindIndex(argument =>
            string.Equals(argument, name, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            return false;
        }

        arguments.RemoveAt(index);
        return true;
    }

    private static void EnsureNoExtraArguments(List<string> arguments)
    {
        if (arguments.Count > 0)
        {
            throw new CliException($"Unexpected argument: {arguments[0]}");
        }
    }

    private static void PrintHelp()
    {
        Console.WriteLine(
            """
            Zhengyan.PortForward.CLI

            Usage:
              Zhengyan.PortForward.CLI [--config <path>] <command> [options]

            Commands:
              config-path
                  Print the effective config file path used by default.

              init [--force]
                  Create an empty config file compatible with Zhengyan.PortForward.GUI.

              list
                  List configured SSH servers and port mappings.

              test [--server <id-or-name>]
                  Test one server, or all servers when --server is omitted.

              start [--server <id-or-name>] [--mapping <id-or-name>]
                  Start selected mappings and keep forwarding until Ctrl+C.

              add-server --name <name> --host <host> [--user <user>] [--password <password>] [--ssh-port <port>] [--bind <ip>]
                  Add a server to the shared config file.

              add-mapping --server <id-or-name> --name <name> --local-port <port> --remote-port <port> [--remote-host <host>]
                  Add a port mapping to a configured server.

            Global options:
              --config, -c <path>
                  Use a specific config file. This can point directly at a GUI-created appsettings.json.

            Environment:
              ZHENGYAN_PORTFORWARD_CONFIG
                  Overrides the default config path when --config is not supplied.

            Default config lookup order:
              1. --config / -c
              2. ZHENGYAN_PORTFORWARD_CONFIG
              3. appsettings.json next to the executable
              4. config/appsettings.json next to the executable (legacy)
              5. %AppData%/Zhengyan.PortForward/appsettings.json
            """);
    }

    private sealed record MappingSelection(ServerConfig Server, PortMappingConfig Mapping);

    private sealed class ParsedCommand
    {
        public string? ConfigPath { get; private init; }

        public string Command { get; private init; } = "help";

        public bool ShowHelp { get; private init; }

        public List<string> Arguments { get; private init; } = [];

        public static ParsedCommand Parse(string[] args)
        {
            string? configPath = null;
            string? command = null;
            var showHelp = false;
            var remaining = new List<string>();

            for (var i = 0; i < args.Length; i++)
            {
                var argument = args[i];
                if (string.Equals(argument, "--help", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(argument, "-h", StringComparison.OrdinalIgnoreCase))
                {
                    showHelp = true;
                    continue;
                }

                if (string.Equals(argument, "--config", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(argument, "-c", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 >= args.Length)
                    {
                        throw new CliException("Missing value for option: --config");
                    }

                    configPath = args[++i];
                    continue;
                }

                if (argument.StartsWith("--config=", StringComparison.OrdinalIgnoreCase))
                {
                    configPath = argument["--config=".Length..];
                    continue;
                }

                if (command is null)
                {
                    command = argument;
                }
                else
                {
                    remaining.Add(argument);
                }
            }

            return new ParsedCommand
            {
                ConfigPath = configPath,
                Command = command ?? "help",
                ShowHelp = showHelp,
                Arguments = remaining
            };
        }
    }

    private sealed class CliException : Exception
    {
        public CliException(string message)
            : base(message)
        {
        }
    }
}
