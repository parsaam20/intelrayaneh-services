; Inno Setup script for intelrayaneh services
#define MyAppName "intelrayaneh services"
#define MyAppVersion "1.1.0"
#define MyAppPublisher "intelrayaneh"
#define MyAppExeName "intelrayaneh-services.exe"
#define SrcDir "C:\Users\parsa1402\AppData\Local\Temp\qwenwork\publish"
#define OutDir "C:\Users\parsa1402\.qwenwork\workspace\2026-12-19\mxtyqk6tecua3rvi\outputs"

[Setup]
AppId={{7F3C9A21-4B6E-4D2F-9C8A-1E5B2D6A0F34}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
DisableWelcomePage=no
OutputDir={#OutDir}
OutputBaseFilename=intelrayaneh-services-Setup
SetupIconFile=
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#SrcDir}\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SrcDir}\questpdf_fonts_lato.br"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SrcDir}\README.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent

[Code]
// Do NOT delete user data on uninstall (data lives in %LOCALAPPDATA%\intelrayaneh-services)
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  // intentionally empty: keep user database and backups
end;
