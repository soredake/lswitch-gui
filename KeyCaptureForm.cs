namespace LswitchGui;

/// <summary>
/// Modal "press a key" capture, so any virtual-key code can be chosen even
/// though the drop-down only lists curated keys. Esc is captured like any other
/// key; the Cancel button is the way out.
/// </summary>
public sealed class KeyCaptureForm : Form
{
    /// <summary>The captured virtual-key code, or null when cancelled.</summary>
    public int? SelectedVk { get; private set; }

    public KeyCaptureForm()
    {
        Text = "Press a key";
        Icon = IconFactory.EnabledIcon;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(360, 104);
        Font = new Font("Segoe UI", 9f, GraphicsUnit.Point);
        KeyPreview = true;

        Controls.Add(new Label
        {
            Text = "Press the key to use for switching the input language:",
            Location = new Point(16, 14),
            AutoSize = true,
        });
        Controls.Add(new Label
        {
            Text = "The key is swallowed, so it stops reaching applications while enabled.",
            Location = new Point(16, 38),
            AutoSize = true,
        });

        var cancelButton = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Location = new Point(260, 68),
            Size = new Size(84, 26),
        };
        Controls.Add(cancelButton);
        CancelButton = cancelButton;

        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.None)
            {
                return;
            }

            SelectedVk = e.KeyValue;
            DialogResult = DialogResult.OK;
            Close();
        };
    }
}
