; Inno Setup script for lswitch-gui.
;
; Structure follows soredake's tdesktop setup.iss (Telegram/build/setup.iss):
; per-user install under {autopf} with PrivilegesRequired=lowest, optional
; auto-start, optional desktop icon, bridged uninstall. An always-on tray app
; must never need admin rights for its own installer.
;
; Build with tools\make-installer.ps1 (publishes the self-contained exe first)
; or directly:  ISCC.exe /DAppVersion=0.0.1 installer\lswitch-gui.iss

#define AppName "lswitch-gui"
#define AppPublisher "soredake"
#define AppUrl "https://github.com/soredake/lswitch-gui"
#define AppExeName "lswitch-gui.exe"
#define SourceDir "..\publish"

#ifndef AppVersion
  #define AppVersion "0.0.1"
#endif

[Setup]
; Keep AppId stable forever: it is what makes upgrades replace instead of stack.
AppId={{12D6AA24-EA56-4D16-ADBA-13FC9CA986AD}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}/issues
AppUpdatesURL={#AppUrl}/releases
VersionInfoVersion={#AppVersion}
VersionInfoDescription={#AppName} Setup

; Tray app: install for the current user, no UAC (matches the app's own elevation model).
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
DisableDirPage=auto
AllowNoIcons=yes
UninstallDisplayIcon={app}\{#AppExeName}
UninstallDisplayName={#AppName}
MinVersion=10.0
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

; Only ask when language detection finds no match for the Windows UI language;
; otherwise Setup silently uses the detected language.
ShowLanguageDialog=auto

; Close the running tray app so the exe can be replaced on upgrade.
CloseApplications=yes
RestartApplications=yes

OutputDir=..\dist
OutputBaseFilename={#AppName}-{#AppVersion}-setup
Compression=lzma2/max
SolidCompression=yes
; Classic (native) controls: the custom-drawn modern controls left the Select
; Language dialog unresponsive (OK dead, dropdown collapsing) on some systems.
; excludelightcontrols also disables Inno's custom styling of the remaining
; controls (the /NOSTYLE behaviour): with styling on, the tasks checklist
; rendered empty and Next did nothing on some systems.
WizardStyle=classic excludelightcontrols
WizardImageFile=wizard.png
WizardSmallImageFile=wizard-small.png
SetupIconFile=app.ico

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "ukrainian"; MessagesFile: "compiler:Languages\Ukrainian.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "german"; MessagesFile: "compiler:Languages\German.isl"
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "french"; MessagesFile: "compiler:Languages\French.isl"
Name: "portuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "polish"; MessagesFile: "compiler:Languages\Polish.isl"
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"

[Tasks]
Name: "autostart"; Description: "Start {#AppName} when you sign in"; GroupDescription: "{cm:AdditionalIcons}"
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\{#AppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion isreadme

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Registry]
; Optional auto-start. The app owns this value from then on (tray toggles, and
; "Elevate on autostart" rewrites it with -elevate), so the installer never
; overwrites a value that already exists.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; \
    ValueName: "{#AppName}"; ValueData: """{app}\{#AppExeName}"""; \
    Flags: uninsdeletevalue; Tasks: autostart; Check: AutostartAbsent

[Run]
Filename: "{app}\{#AppExeName}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent; Check: not WasRunning
Filename: "{app}\{#AppExeName}"; Flags: nowait; Check: WasRunning

[Code]
var
  AppWasRunning: Boolean;

function AutostartAbsent: Boolean;
begin
  Result := not RegValueExists(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', '{#AppName}');
end;

function WasRunning: Boolean;
begin
  Result := AppWasRunning;
end;

{ True if taskkill actually stopped a running instance (exit code 0). }
function StopApp: Boolean;
var
  ResultCode: Integer;
begin
  Result := Exec(ExpandConstant('{sys}\taskkill.exe'), '/f /t /im {#AppExeName}', '',
    SW_HIDE, ewWaitUntilTerminated, ResultCode) and (ResultCode = 0);
end;

{ Stop the tray app before files are replaced. RestartManager alone does not
  close it in silent mode (no window to dismiss) and the exe stays locked. }
function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  AppWasRunning := StopApp;
end;

{ Stop the tray app before uninstalling so the exe is not locked, and remove
  the autostart Run value even if the app (not the installer) created it last.
  Settings in %APPDATA% are deliberately kept. }
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
    StopApp;
  if CurUninstallStep = usPostUninstall then
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', '{#AppName}');
end;
