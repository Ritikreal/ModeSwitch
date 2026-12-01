[Setup]
AppId=ModeSwitch
AppName=ModeSwitch
AppVersion=0.9.0-beta.3
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
OutputDir=..
Compression=lzma2
SolidCompression=yes
CloseApplications=yes
#ifdef Portable
OutputBaseFilename=ModeSwitch-v0.9.0-beta.3-Portable
DefaultDirName={localappdata}\ModeSwitch-Portable
DisableDirPage=yes
Uninstallable=no
#else
DefaultDirName={localappdata}\ModeSwitch
OutputBaseFilename=ModeSwitch-v0.9.0-beta.3-Setup
#endif
[Files]
Source: "..\dist\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "config.json"
Source: "..\dist\config.json"; DestDir: "{app}"; Flags: onlyifdoesntexist uninsneveruninstall
#ifndef Portable
[Icons]
Name: "{userprograms}\ModeSwitch"; Filename: "{app}\ModeSwitch.exe"; WorkingDir: "{app}"
#endif
[Run]
Filename: "{app}\ModeSwitch.exe"; Description: "Launch ModeSwitch"; Flags: nowait postinstall skipifsilent
