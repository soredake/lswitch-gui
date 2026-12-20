# lswitch-gui

A Windows tray GUI for [lswitch](https://haali.net/winutils/) — press one
configurable key to switch the foreground window's input language.

lswitch itself is a tiny console-less C program ([lswitch.c](https://haali.net/winutils/lswitch.c)):
it installs a `WH_KEYBOARD_LL` hook, and when the chosen key is pressed it posts
`WM_INPUTLANGCHANGEREQUEST` / `HKL_NEXT` to the foreground window and swallows
the key so it never reaches the application. lswitch-gui embeds exactly that
logic in-process (see `KeyboardHook.cs`) — no external `lswitch.exe` is bundled,
spawned, or signalled.

![Settings window](docs/settings.png)

## Why C# WinForms (.NET 10)?

| Option | Verdict |
|---|---|
| **C# WinForms (.NET 10)** | Native `NotifyIcon` tray, `System.Windows.Forms.Keys` values *are* the VK codes from the reference tables, HKCU auto-start is a few lines, single-file publish. Windows-only, which this app is. |
| C++ Win32 (raw) | Smallest, no runtime, closest to lswitch.c — but settings window, combo box and persistence are much more manual Win32 code. |
| Rust (`windows` crate) | Small fast binary — tray and settings window are DIY, VK mapping is manual. |
| Go + systray | Cross-platform tray — Windows keyboard hook needs syscall/cgo work, no native settings window. |

.NET 10 (LTS) is targeted rather than .NET 8, whose support ended in November 2026.

## Features (tray icon)

Right-click the tray icon:

- **Enabled** — on/off for the keyboard hook (tray icon shows `EN` / `OFF`).
- **Start with Windows** — auto-start on/off via `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
- **Choose switch key** — curated VK list (default: Menu/Apps `93`, like lswitch; Caps Lock `20` is the classic alternative).
- **Settings...** — window with the same three options; changes apply immediately, closing it keeps the app in the tray.
- **Exit** — quits.

Double-clicking the tray icon also opens Settings, as does starting the app
with `--settings`.

## Switch keys

The number is the Win32 virtual-key code — the same values as
[`System.Windows.Forms.Keys`](https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.keys?view=windowsdesktop-11.0)
and the [key code table](https://www.foreui.com/articles/Key_Code_Table.htm):

| Key | VK |
|---|---|
| Menu / Apps (lswitch default) | 93 |
| Caps Lock | 20 |
| Scroll Lock | 145 |
| Num Lock | 144 |
| Pause / Break | 19 |
| Insert | 45 |
| Right Shift | 161 |
| Right Ctrl | 163 |
| Right Alt | 165 |

Letters/digits and the Win keys are deliberately not offered: the hook swallows
the switch key, so choosing one would break typing / the Start menu. Any other
VK code can be used by editing `KeyCode` in settings.json directly — it shows
up as a “Custom key” entry in the UI.

## Settings & auto-start

- Settings: `%APPDATA%\lswitch-gui\settings.json` (`Enabled`, `AutoStart`, `KeyCode`).
- Auto-start: value `lswitch-gui` under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`,
  pointing at the current exe path. Moving the exe and restarting repairs a stale entry.
  Run the published exe (not `dotnet run`) for a stable auto-start path.

## Build & run

```powershell
dotnet build
.\bin\Debug\net10.0-windows\lswitch-gui.exe --version
```

Publish a single-file exe:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
.\bin\Release\net10.0-windows\win-x64\publish\lswitch-gui.exe
```

The self-contained single-file exe is ~116 MB (bundles the .NET runtime and
WinForms); it needs no .NET installation on the target machine.

## Limitations

- Windows only; one switch key, like lswitch.
- Only the first instance runs (a second launch exits silently).
- Synthetic/injected keystrokes are ignored by the hook (no retrigger loops).
- Uninstall: untick *Start with Windows*, Exit, then delete the exe and `%APPDATA%\lswitch-gui`.
