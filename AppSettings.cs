using System.Text.Json;
using System.Text.Json.Serialization;

namespace LswitchGui;

/// <summary>User settings persisted as JSON under %APPDATA%\lswitch-gui\settings.json.</summary>
public sealed class AppSettings
{
    /// <summary>Whether the keyboard hook that switches language is installed.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Whether to start with Windows (HKCU Run key, see <see cref="AutostartService"/>).</summary>
    public bool AutoStart { get; set; }

    /// <summary>
    /// Whether the auto-start entry runs elevated: the Run value gets "-elevate"
    /// and startup hands off to an elevated instance through UAC (UAC prompt at
    /// logon). Only meaningful while <see cref="AutoStart"/> is true.
    /// </summary>
    public bool AutoStartElevated { get; set; }

    /// <summary>Virtual-key code of the switch key. Default VK_APPS (93), like lswitch.</summary>
    public int KeyCode { get; set; } = (int)Keys.Apps;
}

/// <summary>
/// Source-generated metadata for <see cref="AppSettings"/>. Using the context
/// instead of reflection-based serialization keeps settings working under
/// Native AOT, where reflection metadata is trimmed away.
/// </summary>
[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true, WriteIndented = true)]
[JsonSerializable(typeof(AppSettings))]
internal sealed partial class AppSettingsJsonContext : JsonSerializerContext
{
}

public static class AppSettingsStore
{
    public static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "lswitch-gui",
        "settings.json");

    public static AppSettings Load(string? path = null)
    {
        var effectivePath = path ?? SettingsPath;
        try
        {
            if (!File.Exists(effectivePath))
            {
                return new AppSettings();
            }

            return JsonSerializer.Deserialize(File.ReadAllText(effectivePath), AppSettingsJsonContext.Default.AppSettings)
                ?? new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // A corrupt or unreadable settings file must not stop the tray app from starting.
            return new AppSettings();
        }
    }

    public static void Save(AppSettings settings, string? path = null)
    {
        var effectivePath = path ?? SettingsPath;
        Directory.CreateDirectory(Path.GetDirectoryName(effectivePath)!);
        var tempPath = effectivePath + ".tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(settings, AppSettingsJsonContext.Default.AppSettings));
        File.Move(tempPath, effectivePath, overwrite: true);
    }
}
