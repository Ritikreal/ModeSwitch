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
[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked
[Icons]
Name: "{userdesktop}\ModeSwitch"; Filename: "{app}\ModeSwitch.exe"; WorkingDir: "{app}"; Tasks: desktopicon
Name: "{userprograms}\ModeSwitch"; Filename: "{app}\ModeSwitch.exe"; WorkingDir: "{app}"
#endif
[Run]
Filename: "{app}\ModeSwitch.exe"; Description: "Launch ModeSwitch"; Flags: nowait postinstall skipifsilent

#ifndef Portable
[Code]
function InitializeSetup(): Boolean;
var
  UninstallString, Uninstaller: String;
  Choice, ExitCode: Integer;
begin
  Result := True;
  if WizardSilent then Exit;
  if not RegQueryStringValue(HKCU,
    'Software\Microsoft\Windows\CurrentVersion\Uninstall\ModeSwitch_is1',
    'UninstallString', UninstallString) then Exit;
  Uninstaller := RemoveQuotes(UninstallString);
  if not FileExists(Uninstaller) then Exit;
  Choice := MsgBox('ModeSwitch is already installed.' + #13#10 + #13#10 +
    'Yes: Update / Repair' + #13#10 +
    'No: Uninstall' + #13#10 +
    'Cancel: Exit without changes', mbConfirmation, MB_YESNOCANCEL);
  if Choice = IDYES then Exit;
  Result := False;
  if Choice = IDNO then begin
    if MsgBox('Before uninstalling, restore original Windows settings in ModeSwitch. Configuration and backups are retained.' +
      #13#10 + #13#10 + 'Continue to the uninstaller?', mbConfirmation, MB_YESNO) = IDYES then begin
      if not Exec(Uninstaller, '', '', SW_SHOWNORMAL, ewWaitUntilTerminated, ExitCode) then
        MsgBox('Could not launch the uninstaller. Use Windows Settings > Apps instead.', mbError, MB_OK);
    end;
  end;
end;
#endif
