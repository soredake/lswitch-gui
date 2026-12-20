using System.Security;

namespace LswitchGui;

/// <summary>
/// Owns the tray icon, its context menu and the settings window, and applies
/// <see cref="AppSettings"/> to the hook, the HKCU Run key and the tray UI.
/// </summary>
public sealed class TrayApplicationContext : ApplicationContext
{
    private readonly AppSettings _settings;
    private readonly KeyboardHook _hook = new();
    private readonly NotifyIcon _notifyIcon = new();
    private readonly ContextMenuStrip _menu = new();
    private readonly ToolStripMenuItem _statusItem = new() { Enabled = false };
    private readonly ToolStripMenuItem _enabledItem = new("Enabled");
    private readonly ToolStripMenuItem _autoStartItem = new("Start with Windows");
    private readonly Dictionary<int, ToolStripMenuItem> _keyItems = new();
    private readonly Icon _enabledIcon = IconFactory.Create(enabled: true);
    private readonly Icon _disabledIcon = IconFactory.Create(enabled: false);
    private SettingsForm? _settingsForm;
    private string? _autoStartError;
    private bool _exiting;

    public TrayApplicationContext(AppSettings settings, bool openSettingsAtStartup = false)
    {
        _settings = settings;

        _enabledItem.Click += (_, _) =>
        {
            _settings.Enabled = !_settings.Enabled;
            ApplyAndSave();
        };
        _autoStartItem.Click += (_, _) =>
        {
            _settings.AutoStart = !_settings.AutoStart;
            ApplyAndSave();
        };

        var keyMenu = new ToolStripMenuItem("Choose switch key");
        foreach (var key in SwitchKey.WithCustom(_settings.KeyCode))
        {
            var item = new ToolStripMenuItem(key.Label);
            var vkCode = key.VkCode;
            item.Click += (_, _) =>
            {
                _settings.KeyCode = vkCode;
                ApplyAndSave();
            };
            keyMenu.DropDownItems.Add(item);
            _keyItems[vkCode] = item;
        }

        var settingsItem = new ToolStripMenuItem("Settings...");
        settingsItem.Click += (_, _) => OpenSettings();

        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => ExitApp();

        _menu.Items.AddRange(
        [
            _statusItem,
            new ToolStripSeparator(),
            _enabledItem,
            _autoStartItem,
            keyMenu,
            new ToolStripSeparator(),
            settingsItem,
            new ToolStripSeparator(),
            exitItem,
        ]);

        _notifyIcon.ContextMenuStrip = _menu;
        _notifyIcon.DoubleClick += (_, _) => OpenSettings();

        ApplySettings();
        _notifyIcon.Visible = true;
        if (openSettingsAtStartup)
        {
            OpenSettings();
        }
    }

    private string SwitchKeyName =>
        SwitchKey.Find(_settings.KeyCode)?.DisplayName ?? $"VK {_settings.KeyCode}";

    private void ApplyAndSave()
    {
        ApplySettings();
        try
        {
            AppSettingsStore.Save(_settings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError($"Could not save settings: {ex.Message}");
        }

        _settingsForm?.RefreshControls();
    }

    private void ApplySettings()
    {
        _autoStartError = null;
        try
        {
            // Adopts the current exe path, repairing a stale Run value after a move.
            AutostartService.SetEnabled(_settings.AutoStart);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or SecurityException)
        {
            _settings.AutoStart = AutostartService.IsEnabled();
            _autoStartError = ex.Message;
        }

        if (_settings.Enabled)
        {
            try
            {
                _hook.Start(_settings.KeyCode);
            }
            catch (InvalidOperationException ex)
            {
                _settings.Enabled = false;
                ShowError(ex.Message);
            }
        }
        else
        {
            _hook.Stop();
        }

        UpdateTrayUi();
    }

    private void UpdateTrayUi()
    {
        _enabledItem.Checked = _settings.Enabled;
        _autoStartItem.Checked = _settings.AutoStart;
        foreach (var (vkCode, item) in _keyItems)
        {
            item.Checked = vkCode == _settings.KeyCode;
        }

        _statusItem.Text = _settings.Enabled
            ? (_autoStartError is null
                ? $"Active — {SwitchKeyName} switches language"
                : $"Active — auto-start failed: {_autoStartError}")
            : "Disabled";

        var icon = _settings.Enabled ? _enabledIcon : _disabledIcon;
        if (_notifyIcon.Icon != icon)
        {
            _notifyIcon.Icon = icon;
        }

        var tooltip = $"lswitch-gui ({(_settings.Enabled ? "enabled" : "disabled")}) — {SwitchKeyName}";
        _notifyIcon.Text = tooltip.Length <= 63 ? tooltip : tooltip[..63];
    }

    private void OpenSettings()
    {
        if (_settingsForm is null || _settingsForm.IsDisposed)
        {
            _settingsForm = new SettingsForm(
                _settings,
                SwitchKey.WithCustom(_settings.KeyCode),
                onChanged: ApplyAndSave)
            {
                Icon = _settings.Enabled ? _enabledIcon : _disabledIcon,
            };
        }

        _settingsForm.RefreshControls();
        _settingsForm.Show();
        _settingsForm.Activate();
    }

    private void ExitApp()
    {
        _exiting = true;
        _notifyIcon.Visible = false;
        _settingsForm?.CloseForGood();
        _hook.Dispose();
        Application.Exit();
        ExitThread();
    }

    private static void ShowError(string message) =>
        MessageBox.Show(message, "lswitch-gui", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    protected override void Dispose(bool disposing)
    {
        if (disposing && !_exiting)
        {
            _exiting = true;
            _notifyIcon.Visible = false;
            _settingsForm?.CloseForGood();
            _settingsForm?.Dispose();
            _hook.Dispose();
            _menu.Dispose();
            _notifyIcon.Dispose();
            _enabledIcon.Dispose();
            _disabledIcon.Dispose();
        }

        base.Dispose(disposing);
    }
}
