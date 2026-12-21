# lswitch-gui 0.0.2 (2026-12-21)

## What's New

### Native AOT – 65% smaller exe, 86% smaller installer
- Switched from self‑contained .NET runtime to **Native AOT** (`<PublishAot>true</PublishAot>`), which strips out the CLR/JIT and compiles only the code your app uses.
- **Standalone exe:** 17.7 MB (was 49.7 MB) – a 65% reduction.
- **Installer:** 6.4 MB (was 44.8 MB) – an 86% reduction (LZMA2 compresses the native binary extremely well).
- The app now starts instantly and uses less idle memory.

### JSON serialization works under AOT trimming
- Replaced reflection‑based `System.Text.Json` deserialization of settings with a **source‑generated context** (`AppSettingsJsonContext`).
- This keeps settings loading reliable under AOT (no `IL3050` warnings) and eliminates runtime reflection for the persistence layer.

### No behavior changes
 - All features remain identical: tray icon, keyboard hook, elevation model, auto‑start, Task Scheduler support, any‑key picker.
 - Settings (`%APPDATA%\lswitch‑gui\settings.json`) are compatible – no migration needed.

## Build changes

- `lswitch‑gui.csproj` includes the AOT & size‑optimization switches (`OptimizationPreference=Size`, `IlcFoldIdenticalMethodBodies=true`, `InvariantGlobalization=true`).
- `tools\make‑installer.ps1` no longer passes redundant `--self‑contained` and `-p:PublishSingleFile` flags (AOT implies a single native executable).
- No extra dependencies – source generation is part of `System.Text.Json` in .NET 10.

## Known limitations

- WinForms is not officially supported with trimming; the SDK warning `NETSDK1175` is suppressed because the app only uses basic controls and has been verified under AOT.
- The `InvariantGlobalization` flag removes unnecessary ICU culture tables – the app is English‑only, which fits its target.

## File signatures

```
lswitch-gui.csproj: <Version>0.0.2</Version>, <PublishAot>true</PublishAot>, <OptimizationPreference>Size</OptimizationPreference>
AppSettings.cs: added [JsonSourceGenerationOptions], [JsonSerializable], AppSettingsJsonContext class
tools\make-installer.ps1: simplified dotnet publish invocation (AOT implies self-contained single file)
```

## SHA‑256 checksums

```
lswitch-gui-0.0.2-setup.exe: (t.b.d. after asset creation)
```

---
Previous release: [v0.0.1](https://github.com/soredake/lswitch-gui/releases/tag/v0.0.1)