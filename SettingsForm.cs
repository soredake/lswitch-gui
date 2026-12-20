namespace LswitchGui;

/// <summary>
/// Settings window opened from the tray icon. Changes apply immediately (there is
/// no OK/Cancel round-trip), matching tray-app conventions. Closing the window
/// only hides it; the app keeps running in the tray.
/// </summary>
public sealed class SettingsForm : Form
{
    private readonly AppSettings _settings;
    private readonly IReadOnlyList<SwitchKey> _keys;
    private readonly Action _onChanged;

    private readonly CheckBox _enabledCheck = new();
    private readonly CheckBox _autoStartCheck = new();
    private readonly ComboBox _keyCombo = new();

    private bool _syncing;
    private bool _allowClose;

    public SettingsForm(AppSettings settings, IReadOnlyList<SwitchKey> keys, Action onChanged)
    {
        _settings = settings;
        _keys = keys;
        _onChanged = onChanged;

        Text = "lswitch-gui — Settings";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(380, 226);
        Font = new Font("Segoe UI", 9f, GraphicsUnit.Point);
        Padding = new Padding(16);

        _enabledCheck.Text = "Enabled — press the switch key to change input language";
        _enabledCheck.Location = new Point(16, 14);
        _enabledCheck.AutoSize = true;
        _enabledCheck.TabIndex = 0;
        _enabledCheck.CheckedChanged += (_, _) => ApplyChange(() => _settings.Enabled = _enabledCheck.Checked);
        Controls.Add(_enabledCheck);

        _autoStartCheck.Text = "Start with Windows (auto-start)";
        _autoStartCheck.Location = new Point(16, 42);
        _autoStartCheck.AutoSize = true;
        _autoStartCheck.TabIndex = 1;
        _autoStartCheck.CheckedChanged += (_, _) => ApplyChange(() => _settings.AutoStart = _autoStartCheck.Checked);
        Controls.Add(_autoStartCheck);

        var keyLabel = new Label
        {
            Text = "Switch key:",
            Location = new Point(16, 78),
            AutoSize = true,
            TabIndex = 2,
        };
        Controls.Add(keyLabel);

        _keyCombo.Location = new Point(16, 102);
        _keyCombo.Width = 348;
        _keyCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _keyCombo.TabIndex = 3;
        _keyCombo.AccessibleName = "Switch key";
        foreach (var key in _keys)
        {
            _keyCombo.Items.Add(key.Label);
        }

        _keyCombo.SelectedIndexChanged += (_, _) =>
        {
            if (_keyCombo.SelectedIndex >= 0)
            {
                ApplyChange(() => _settings.KeyCode = _keys[_keyCombo.SelectedIndex].VkCode);
            }
        };
        Controls.Add(_keyCombo);

        var hint = new Label
        {
            Text = "The switch key is swallowed (not sent to the app), exactly like lswitch. "
                + "Changes apply immediately; closing this window keeps the app in the tray.",
            Location = new Point(16, 138),
            Size = new Size(348, 56),
            TabIndex = 4,
        };
        Controls.Add(hint);

        var closeButton = new Button
        {
            Text = "Close",
            Location = new Point(284, 196),
            Size = new Size(80, 24),
            TabIndex = 5,
        };
        closeButton.Click += (_, _) => Hide();
        Controls.Add(closeButton);

        RefreshControls();
    }

    /// <summary>Re-reads the settings instance into the controls (used after tray-menu changes).</summary>
    public void RefreshControls()
    {
        _syncing = true;
        try
        {
            _enabledCheck.Checked = _settings.Enabled;
            _autoStartCheck.Checked = _settings.AutoStart;
            var index = -1;
            for (var i = 0; i < _keys.Count; i++)
            {
                if (_keys[i].VkCode == _settings.KeyCode)
                {
                    index = i;
                    break;
                }
            }

            _keyCombo.SelectedIndex = index;
        }
        finally
        {
            _syncing = false;
        }
    }

    /// <summary>Closes for real (used when exiting from the tray menu).</summary>
    public void CloseForGood()
    {
        _allowClose = true;
        Close();
    }

    private void ApplyChange(Action mutate)
    {
        if (_syncing)
        {
            return;
        }

        mutate();
        _onChanged();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        base.OnFormClosing(e);
    }
}
