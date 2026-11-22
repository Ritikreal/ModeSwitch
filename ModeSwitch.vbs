' Silent Launcher for ModeSwitch (Runs without showing PowerShell console window)
Set WshShell = CreateObject("WScript.Shell")
WshShell.Run "powershell.exe -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File ""C:\Users\ritik\Tools\ModeSwitch\ModeSwitch.ps1""", 0, False
Set WshShell = Nothing
