#ifndef TopBarVersion
  #define TopBarVersion "0.1.0"
#endif

[Setup]
AppId={{0B37BDCC-4BB5-493B-9BD7-A306D6DC6531}
AppName=TopBar
AppVersion={#TopBarVersion}
AppPublisher=TopBar contributors
AppPublisherURL=https://github.com/asim1909/TopBar
AppSupportURL=https://github.com/asim1909/TopBar/issues
DefaultDirName={localappdata}\Programs\TopBar
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.22000
WizardStyle=modern
SetupIconFile=..\assets\TopBar.ico
OutputDir=..\artifacts\setup
OutputBaseFilename=TopBar-Setup
Compression=lzma2
SolidCompression=yes
CloseApplications=yes
RestartApplications=no
UninstallDisplayName=TopBar
UninstallDisplayIcon={app}\TopBar.exe

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked

[Files]
Source: "..\artifacts\win-x64\TopBar.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\docs\licenses\*"; DestDir: "{app}\licenses"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{userprograms}\TopBar"; Filename: "{app}\TopBar.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\TopBar"; Filename: "{app}\TopBar.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\TopBar.exe"; Description: "Launch TopBar"; Flags: nowait postinstall skipifsilent unchecked

[Code]
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  RunKey, Entry, InstalledPath: String;
begin
  if CurUninstallStep <> usPostUninstall then Exit;
  RunKey := 'Software\Microsoft\Windows\CurrentVersion\Run';
  InstalledPath := ExpandConstant('{app}\TopBar.exe');
  if RegQueryStringValue(HKCU, RunKey, 'TopBar', Entry) then
  begin
    if CompareText(Entry, '"' + InstalledPath + '"') = 0 then
      RegDeleteValue(HKCU, RunKey, 'TopBar');
  end;
end;
