namespace LswitchGui;

/// <summary>
/// Settings window opened from the tray icon. Changes apply immediately (there is
/// no OK/Cancel round-trip), matching tray-app conventions. Closing the window
/// only hides it; the app keeps running in the tray.
/// </summary>
public sealed class SettingsForm : Form
{
    private readonly AppSettings _settings;
    private readonly Action _onChanged;
    private readonly Action _restartElevated;

    private readonly CheckBox _enabledCheck = new();
    private readonly CheckBox _autoStartCheck = new();
    private readonly CheckBox _autoStartElevatedCheck = new();
    private readonly ComboBox _keyCombo = new();

    private bool _syncing;
    private bool _allowClose;

    public SettingsForm(
        AppSettings settings,
        bool elevated,
        Action restartElevated,
        Action onChanged)
    {
        _settings = settings;
        _onChanged = onChanged;
        _restartElevated = restartElevated;

        Text = "lswitch-gui — Settings";
        Icon = IconFactory.EnabledIcon;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(396, 316);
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
        _autoStartCheck.CheckedChanged += (_, _) => ApplyChange(() =>
        {
            _settings.AutoStart = _autoStartCheck.Checked;
            if (!_settings.AutoStart)
            {
                _settings.AutoStartElevated = false;
            }
        });
        Controls.Add(_autoStartCheck);

        _autoStartElevatedCheck.Text = "Elevate on autostart (UAC prompt at logon)";
        _autoStartElevatedCheck.Location = new Point(16, 70);
        _autoStartElevatedCheck.AutoSize = true;
        _autoStartElevatedCheck.TabIndex = 2;
        _autoStartElevatedCheck.CheckedChanged += (_, _) =>
            ApplyChange(() => _settings.AutoStartElevated = _autoStartElevatedCheck.Checked);
        Controls.Add(_autoStartElevatedCheck);

        var keyLabel = new Label
        {
            Text = "Switch key:",
            Location = new Point(16, 102),
            AutoSize = true,
            TabIndex = 3,
        };
        Controls.Add(keyLabel);

        _keyCombo.Location = new Point(16, 126);
        _keyCombo.Width = 284;
        _keyCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _keyCombo.TabIndex = 4;
        _keyCombo.AccessibleName = "Switch key";
        _keyCombo.SelectedIndexChanged += (_, _) =>
        {
            if (!_syncing && _keyCombo.SelectedIndex >= 0)
            {
                var keys = CurrentKeys();
                ApplyChange(() => _settings.KeyCode = keys[_keyCombo.SelectedIndex].VkCode);
            }
        };
        Controls.Add(_keyCombo);

        var chooseButton = new Button
        {
            Text = "Any key...",
            Location = new Point(306, 125),
            Size = new Size(74, 25),
            TabIndex = 5,
            AccessibleName = "Choose any key",
        };
        chooseButton.Click += (_, _) => ChooseAnyKey();
        Controls.Add(chooseButton);

        var hint = new Label
        {
            Text = "The switch key is swallowed (not sent to the app), exactly like lswitch. "
                + "Changes apply immediately; closing this window keeps the app in the tray.",
            Location = new Point(16, 162),
            Size = new Size(364, 58),
            TabIndex = 6,
        };
        Controls.Add(hint);

        var elevationLabel = new Label
        {
            Text = elevated
                ? "Running as administrator."
                : "Not elevated: Windows blocks the switch key while an elevated window is in the foreground.",
            Location = new Point(16, 226),
            Size = new Size(364, 34),
            TabIndex = 7,
        };
        Controls.Add(elevationLabel);

        var elevateButton = new Button
        {
            Text = "Restart as administrator...",
            Location = new Point(16, 272),
            Size = new Size(170, 26),
            TabIndex = 8,
            Enabled = !elevated,
        };
        elevateButton.Click += (_, _) => _restartElevated();
        Controls.Add(elevateButton);

        var closeButton = new Button
        {
            Text = "Close",
            Location = new Point(300, 272),
            Size = new Size(80, 26),
            TabIndex = 9,
        };
        closeButton.Click += (_, _) => Hide();
        Controls.Add(closeButton);

        RefreshControls();
    }

    /// <summary>Curated keys plus the currently stored code when it is not curated.</summary>
    private IReadOnlyList<SwitchKey> CurrentKeys() => SwitchKey.WithCustom(_settings.KeyCode);

    private void ChooseAnyKey()
    {
        using var capture = new KeyCaptureForm();
        if (capture.ShowDialog(this) != DialogResult.OK || capture.SelectedVk is not { } vk)
        {
            return;
        }

        ApplyChange(() => _settings.KeyCode = vk);
    }

    /// <summary>Re-reads the settings instance into the controls (used after tray-menu changes).</summary>
    public void RefreshControls()
    {
        _syncing = true;
        try
        {
            _enabledCheck.Checked = _settings.Enabled;
            _autoStartCheck.Checked = _settings.AutoStart;
            _autoStartElevatedCheck.Enabled = _settings.AutoStart;
            _autoStartElevatedCheck.Checked = _settings.AutoStartElevated;

            var keys = CurrentKeys();
            _keyCombo.BeginUpdate();
            _keyCombo.Items.Clear();
            foreach (var key in keys)
            {
                _keyCombo.Items.Add(key.Label);
            }

            for (var i = 0; i < keys.Count; i++)
            {
                if (keys[i].VkCode == _settings.KeyCode)
                {
                    _keyCombo.SelectedIndex = i;
                    break;
                }
            }

            _keyCombo.EndUpdate();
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
