[Setup]
AppId={{170650F1-55F7-485B-A494-D3CE7E293595}
AppName=Frameryn
AppVersion=0.1.0-preview
AppVerName=Frameryn 0.1.0 Preview
AppPublisher=FMS Gaming
AppPublisherURL=https://github.com/FMSGaming
AppCopyright=Copyright 2026 FMS Gaming and LARP contributors
VersionInfoCompany=FMS Gaming
VersionInfoDescription=Frameryn Setup by FMS Gaming (FMSGaming)
VersionInfoVersion=0.1.0.0
VersionInfoProductName=Frameryn
DefaultDirName={localappdata}\Programs\FMS Gaming\Frameryn
DefaultGroupName=Frameryn
DisableProgramGroupPage=yes
DisableDirPage=no
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
OutputDir=..\artifacts
OutputBaseFilename=Frameryn-0.1.0-Setup-x64
UninstallDisplayIcon={app}\Frameryn.exe
SetupIconFile=..\out\Frameryn.ico
Compression=lzma2/normal
SolidCompression=yes
WizardStyle=modern
LicenseFile=..\LICENSE
Uninstallable=not IsTest
CreateUninstallRegKey=not IsTest
UsePreviousAppDir=no
[Files]
Source: "..\out\Package\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{group}\Frameryn"; Filename: "{app}\Frameryn.exe"; Check: not IsTest
[Run]
Filename: "{app}\Frameryn.exe"; Description: "Open Frameryn"; Flags: nowait postinstall skipifsilent
[Code]
function IsTest: Boolean;
begin
  Result := ExpandConstant('{param:smoke|0}') = '1';
end;
