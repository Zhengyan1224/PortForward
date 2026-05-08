using System.Text.Json;
using Zhengyan.PortForward.Core.Models;

namespace Zhengyan.PortForward.Core.Services;

public sealed class ConfigStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _filePath;

    public ConfigStore(string filePath)
    {
        _filePath = filePath;
    }

    public string FilePath => _filePath;

    public async Task<AppConfig> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_filePath))
        {
            return new AppConfig();
        }

        await using var stream = File.OpenRead(_filePath);
        var config = await JsonSerializer.DeserializeAsync<AppConfig>(
            stream,
            JsonOptions,
            cancellationToken);

        return config ?? new AppConfig();
    }

    public async Task SaveAsync(AppConfig config, CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var stream = File.Create(_filePath);
        await JsonSerializer.SerializeAsync(
            stream,
            config,
            JsonOptions,
            cancellationToken);
    }
}
