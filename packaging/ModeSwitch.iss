#ifndef Portable
#define Portable 0
#endif
[Setup]
AppId=ModeSwitch
AppName=ModeSwitch
AppVersion=0.9.0-beta.2
DefaultDirName={localappdata}\ModeSwitch
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
OutputDir=..
Compression=lzma2
SolidCompression=yes
CloseApplications=yes
#if Portable
OutputBaseFilename=ModeSwitch-v0.9.0-beta.2-Portable
DefaultDirName={localappdata}\ModeSwitch-Portable
DisableDirPage=yes
Uninstallable=no
#else
OutputBaseFilename=ModeSwitch-v0.9.0-beta.2-Setup
#endif
[Files]
Source: "..\dist\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "config.json"
Source: "..\dist\config.json"; DestDir: "{app}"; Flags: onlyifdoesntexist uninsneveruninstall
#if !Portable
[Icons]
Name: "{userprograms}\ModeSwitch"; Filename: "{app}\ModeSwitch.exe"; WorkingDir: "{app}"
#endif
[Run]
Filename: "{app}\ModeSwitch.exe"; Description: "Launch ModeSwitch"; Flags: nowait postinstall skipifsilent
