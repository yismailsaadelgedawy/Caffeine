using System.Text.Json.Serialization;

namespace Caffeine;

/// <summary>The persisted settings. Only the target executable path is stored.</summary>
internal sealed class AppConfig
{
    public string? TargetPath { get; set; }

    /// <summary>The executable's file name for display, or null when no usable path is configured.</summary>
    [JsonIgnore]
    public string? TargetFileName
    {
        get
        {
            if (string.IsNullOrWhiteSpace(TargetPath))
            {
                return null;
            }

            try
            {
                string name = Path.GetFileName(TargetPath.Trim());
                return string.IsNullOrWhiteSpace(name) ? null : name;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }

    /// <summary>The image name (without .exe) used for process lookup, or null when unconfigured.</summary>
    [JsonIgnore]
    public string? TargetProcessName
    {
        get
        {
            string? fileName = TargetFileName;
            if (fileName is null)
            {
                return null;
            }

            try
            {
                string processName = Path.GetFileNameWithoutExtension(fileName);
                return string.IsNullOrWhiteSpace(processName) ? null : processName;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
