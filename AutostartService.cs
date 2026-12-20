using Microsoft.Win32;

namespace LswitchGui;

/// <summary>
/// Auto-start via the per-user HKCU Run key. No administrator rights needed.
/// The value always points at the current executable path, so moving the exe
/// and restarting the app repairs a stale entry.
/// </summary>
public static class AutostartService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public const string ValueName = "lswitch-gui";

    /// <summary>Switch that asks startup to hand off to an elevated instance (superf4 uses "-elevate").</summary>
    public const string ElevateArgument = "-elevate";

    public static string CurrentExePath => ElevationService.ExePath;

    public static string BuildCommand(string exePath, bool elevated = false) =>
        elevated ? $"\"{exePath}\" {ElevateArgument}" : $"\"{exePath}\"";

    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
        return key?.GetValue(ValueName) is string;
    }

    /// <summary>Writes or removes the Run value so it matches <paramref name="enabled"/> and <paramref name="elevated"/>.</summary>
    public static void SetEnabled(bool enabled, bool elevated = false)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
            ?? throw new InvalidOperationException($"Could not open HKCU\\{RunKeyPath} for writing.");

        if (enabled)
        {
            key.SetValue(ValueName, BuildCommand(CurrentExePath, elevated));
        }
        else
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }
}
