using Microsoft.Win32;

namespace Caffeine;

/// <summary>
/// Registers Caffeine under the current user's Run key. Writing HKCU never needs
/// administrator rights.
/// </summary>
internal sealed class StartupRegistration
{
    internal const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    internal const string ValueName = "Caffeine";

    private readonly string _keyPath;
    private readonly string _valueName;

    public StartupRegistration(string keyPath = RunKeyPath, string valueName = ValueName)
    {
        _keyPath = keyPath;
        _valueName = valueName;
    }

    /// <summary>True when a non-empty startup command is registered for this value.</summary>
    public bool IsEnabled()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(_keyPath, writable: false);
        return key?.GetValue(_valueName) is string command && command.Length > 0;
    }

    /// <summary>Registers the currently running executable for launch at sign-in.</summary>
    public void Enable()
    {
        string? executablePath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(executablePath))
        {
            throw new InvalidOperationException("Could not determine the Caffeine executable path.");
        }

        using RegistryKey key = Registry.CurrentUser.CreateSubKey(_keyPath, writable: true)
            ?? throw new InvalidOperationException("Could not open the startup registry key.");
        key.SetValue(_valueName, BuildCommand(executablePath), RegistryValueKind.String);
    }

    /// <summary>Removes the startup command. Does nothing when it is already absent.</summary>
    public void Disable()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(_keyPath, writable: true);
        key?.DeleteValue(_valueName, throwOnMissingValue: false);
    }

    /// <summary>Quoted path, the form the Run key expects for paths containing spaces.</summary>
    public static string BuildCommand(string executablePath)
    {
        return "\"" + executablePath + "\"";
    }
}
