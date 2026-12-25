using System.Text.Json;

namespace Caffeine;

/// <summary>Loads and saves <see cref="AppConfig"/> as a small JSON file.</summary>
internal sealed class ConfigStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    private readonly string _filePath;

    public ConfigStore(string filePath)
    {
        _filePath = filePath;
    }

    public static ConfigStore CreateDefault()
    {
        string directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Caffeine");
        return new ConfigStore(Path.Combine(directory, "config.json"));
    }

    /// <summary>
    /// Reads the configuration. A missing, unreadable, or malformed file behaves exactly
    /// like a fresh install: no target is configured.
    /// </summary>
    public AppConfig Load()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                return new AppConfig();
            }

            string json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<AppConfig>(json, SerializerOptions) ?? new AppConfig();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new AppConfig();
        }
    }

    /// <summary>Writes the configuration atomically: a temp file is moved over the real file.</summary>
    public void Save(AppConfig config)
    {
        string? directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string json = JsonSerializer.Serialize(config, SerializerOptions);
        string temporaryPath = _filePath + ".tmp";
        File.WriteAllText(temporaryPath, json);
        File.Move(temporaryPath, _filePath, overwrite: true);
    }
}
