#ifndef AppVersion
  #error AppVersion is required
#endif
#ifndef PublishDir
  #error PublishDir is required
#endif
#ifndef OutputDir
  #error OutputDir is required
#endif
[Setup]
AppId={{B7098DD9-8E86-4770-B741-E6C5345EC9A3}
AppName=Tunix Connect - Irmak Edition
AppVersion={#AppVersion}
AppPublisher=Tunix
DefaultDirName={localappdata}\Programs\Tunix Connect
DefaultGroupName=Tunix Connect
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#OutputDir}
OutputBaseFilename=Tunix-Connect-{#AppVersion}-win-x64-setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\Tunix.Connect.Desktop.exe
CloseApplications=no
RestartApplications=no
DisableProgramGroupPage=yes
[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked
Name: "startup"; Description: "Start Tunix Connect when I sign in"; Flags: unchecked
[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{userprograms}\Tunix Connect"; Filename: "{app}\Tunix.Connect.Desktop.exe"
Name: "{userdesktop}\Tunix Connect"; Filename: "{app}\Tunix.Connect.Desktop.exe"; Tasks: desktopicon
Name: "{userstartup}\Tunix Connect"; Filename: "{app}\Tunix.Connect.Desktop.exe"; Tasks: startup
[Run]
Filename: "{app}\Tunix.Connect.Desktop.exe"; Description: "Open Tunix Connect"; Flags: nowait postinstall skipifsilent
[Code]
function AppRunning(): Boolean;
begin
  Result := CheckForMutexes('Local\Tunix.Connect.IrmakEdition');
end;
function InitializeSetup(): Boolean;
begin
  Result := not AppRunning();
  if not Result then
    MsgBox('Exit Tunix Connect from its system tray menu before installing or updating.', mbError, MB_OK);
end;
function InitializeUninstall(): Boolean;
begin
  Result := not AppRunning();
  if not Result then
    MsgBox('Exit Tunix Connect from its system tray menu before uninstalling.', mbError, MB_OK);
end;
