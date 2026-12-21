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

- **Enabled** - on/off for the keyboard hook (tray icon shows `EN` / `OFF`).
- **Restart as administrator...** - relaunch elevated through UAC so the hook also works while an elevated window is in the foreground (shows *Running as administrator* when already elevated).
- **Start with Windows** - auto-start on/off via `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
- **Elevate on autostart** - the Run entry carries `-elevate`, so startup hands off to an elevated instance (UAC prompt at logon). Superf4's approach.
- **Choose switch key** - curated VK list (default: Menu/Apps `93`, like lswitch; Caps Lock `20` is the classic alternative). A key captured in Settings shows up here too.
- **Settings...** - window with the same options; changes apply immediately, closing it keeps the app in the tray.
- **Exit** - quits.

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
the switch key, so choosing one would break typing / the Start menu.

Any other VK code (function keys, media keys, F13-F24, ...) can be picked with
**Choose any key...** in Settings: press the key in the small dialog and it is
stored as a custom entry. The same warning applies - the key is swallowed.

## Settings & auto-start

- Settings: `%APPDATA%\lswitch-gui\settings.json` (`Enabled`, `AutoStart`,
  `AutoStartElevated`, `KeyCode`). Missing or unknown values fall back to defaults.
- Auto-start: value `lswitch-gui` under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`,
  pointing at the current exe path (`"exe" -elevate` when *Elevate on autostart* is on).
  Moving the exe and restarting repairs a stale entry.
  Run the published exe (not `dotnet run`) for a stable auto-start path.
- Elevation: *Restart as administrator...* runs the exe through the UAC `runas`
  verb and exits the current instance; declining UAC keeps the old one running.
  The `-elevate` startup argument does the same handoff at logon.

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

## Installer

`installer\lswitch-gui.iss` is an [Inno Setup 6](https://jrsoftware.org/isinfo.php)
script modelled on soredake's Telegram and syncplay setups. It installs per-user
(`PrivilegesRequired=lowest`, no UAC), so the tray app and its own elevation
model are unaffected.

```powershell
winget install JRSoftware.InnoSetup   # once, on the build machine only
powershell -File tools\make-installer.ps1
```

Inno Setup is a *build-time* tool: end users never need it, winget, or .NET —
the installer ships the self-contained exe. Any way of getting ISCC works
(`jrsoftware.org` download, `choco install innosetup`, already installed).

`tools\make-installer.ps1` publishes the self-contained single-file exe to
`publish\` and compiles `dist\lswitch-gui-<version>-setup.exe` (~45 MB).
The application icon (`installer\app.ico`) is embedded into both the app exe
(`<ApplicationIcon>`) and the installer. Options: `-SkipPublish` to reuse
`publish\`, `-SkipCompile` to stop after publishing. The version comes from
`<Version>` in the csproj.

Installer behaviour:

- Installs to `{autopf}\lswitch-gui` (per-user `%LOCALAPPDATA%\Programs`), with
  Start-menu shortcut and an optional desktop icon.
- Optional *Start lswitch-gui when you sign in* task writes the HKCU Run value
  only when one does not exist yet, so it never overrides the tray's
  *Elevate on autostart* (`-elevate`) choice.
- UI in English, Ukrainian, Russian, German, Spanish, French, Portuguese,
  Polish, Turkish, Japanese and Korean; the language follows Windows.
- Upgrades close a running instance and restart it afterwards (the app has no
  main window that RestartManager could close in silent installs). Uninstall
  also stops a running instance and removes the autostart Run entry.
- Settings in `%APPDATA%\lswitch-gui` survive upgrades and uninstall; delete
  that folder manually for a complete removal.


The self-contained single-file exe is ~116 MB (bundles the .NET runtime and
WinForms); it needs no .NET installation on the target machine.

## Limitations

- Windows only; one switch key, like lswitch.
- Only the first instance runs (a second launch exits silently; an elevated
  instance waits up to 5 s for the non-elevated one to hand over).
- Synthetic/injected keystrokes are ignored by the hook (no retrigger loops).
- Without the installer, removal is manual: untick *Start with Windows*, Exit,
  then delete the exe and `%APPDATA%\lswitch-gui`.

## Licence

Licensed under the GNU General Public License v3.0 — see [LICENSE](LICENSE).
