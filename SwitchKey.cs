namespace LswitchGui;

/// <summary>
/// A key that can be chosen as the language-switch key. The numeric value is the
/// Win32 virtual-key code, which is exactly <see cref="Keys"/> member values
/// (see https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.keys).
/// </summary>
public sealed record SwitchKey(Keys Key, string DisplayName, string? Note = null)
{
    public int VkCode => (int)Key;

    public string Label => Note is null
        ? $"{DisplayName} (VK {VkCode})"
        : $"{DisplayName} (VK {VkCode}) — {Note}";

    /// <summary>
    /// Curated candidates that make sense as a standalone switch key. Keys like
    /// letters/digits or Left Win are deliberately excluded: the hook swallows
    /// the switch key, so picking one would make it unusable for typing.
    /// Any other VK code can still be used by editing settings.json directly.
    /// </summary>
    public static readonly IReadOnlyList<SwitchKey> All =
    [
        new(Keys.Apps, "Menu / Apps", "lswitch default"),
        new(Keys.CapsLock, "Caps Lock", "won't toggle Caps Lock"),
        new(Keys.Scroll, "Scroll Lock"),
        new(Keys.NumLock, "Num Lock", "may interfere with the numpad"),
        new(Keys.Pause, "Pause / Break"),
        new(Keys.Insert, "Insert"),
        new(Keys.RShiftKey, "Right Shift"),
        new(Keys.RControlKey, "Right Ctrl"),
        new(Keys.RMenu, "Right Alt"),
    ];

    public static SwitchKey? Find(int vkCode) => All.FirstOrDefault(k => k.VkCode == vkCode);

    /// <summary>Human name from the <see cref="Keys"/> enum, falling back to the VK number.</summary>
    public static string Describe(int vkCode)
    {
        var name = ((Keys)vkCode).ToString();
        return name.All(char.IsAsciiDigit) ? $"VK {vkCode}" : name;
    }

    public static SwitchKey Custom(int vkCode) => new((Keys)vkCode, Describe(vkCode), "custom");

    /// <summary>The curated list, plus a custom entry when the stored code is not curated.</summary>
    public static IReadOnlyList<SwitchKey> WithCustom(int vkCode)
    {
        return Find(vkCode) is null ? [Custom(vkCode), .. All] : All;
    }
}
