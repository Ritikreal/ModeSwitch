' Silent launcher for ModeSwitch relative to this script's directory
Option Explicit
Dim fso, sh, rootDir, exePath, psPath
Set fso = CreateObject("Scripting.FileSystemObject")
Set sh = CreateObject("WScript.Shell")
rootDir = fso.GetParentFolderName(WScript.ScriptFullName)
exePath = fso.BuildPath(rootDir, "ModeSwitch.exe")
psPath = fso.BuildPath(rootDir, "ModeSwitch.ps1")

If fso.FileExists(exePath) Then
    sh.CurrentDirectory = rootDir
    sh.Run """" & exePath & """", 1, False
ElseIf fso.FileExists(psPath) Then
    sh.CurrentDirectory = rootDir
    sh.Run "powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File """ & psPath & """", 0, False
End If

Set sh = Nothing
Set fso = Nothing
