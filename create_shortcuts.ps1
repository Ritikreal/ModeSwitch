$WshShell = New-Object -ComObject WScript.Shell
$desktopPath = [System.Environment]::GetFolderPath([System.Environment+SpecialFolder]::Desktop)

# 1. Main ModeSwitch Executable Shortcut
$shortcut = $WshShell.CreateShortcut((Join-Path $desktopPath "ModeSwitch.lnk"))
$shortcut.TargetPath = "C:\Users\ritik\Tools\ModeSwitch\ModeSwitch.exe"
$shortcut.WorkingDirectory = "C:\Users\ritik\Tools\ModeSwitch"
$shortcut.IconLocation = "C:\Users\ritik\Tools\ModeSwitch\assets\everyday.ico, 0"
$shortcut.Description = "ModeSwitch - AtlasOS Profile Manager"
$shortcut.Save()

# 2. Direct Quick Switch: Gaming Mode Shortcut
$gamingShortcut = $WshShell.CreateShortcut((Join-Path $desktopPath "Switch to Gaming Mode.lnk"))
$gamingShortcut.TargetPath = "powershell.exe"
$gamingShortcut.Arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -Command `". 'C:\Users\ritik\Tools\ModeSwitch\core\ProfileEngine.ps1'; Apply-Profile -ProfileName 'Gaming' -Quiet`""
$gamingShortcut.WorkingDirectory = "C:\Users\ritik\Tools\ModeSwitch"
$gamingShortcut.IconLocation = "C:\Users\ritik\Tools\ModeSwitch\assets\gaming.ico, 0"
$gamingShortcut.Description = "Quick switch to Gaming Profile"
$gamingShortcut.Save()

# 3. Direct Quick Switch: Development Mode Shortcut
$devShortcut = $WshShell.CreateShortcut((Join-Path $desktopPath "Switch to Development Mode.lnk"))
$devShortcut.TargetPath = "powershell.exe"
$devShortcut.Arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -Command `". 'C:\Users\ritik\Tools\ModeSwitch\core\ProfileEngine.ps1'; Apply-Profile -ProfileName 'Development' -Quiet`""
$devShortcut.WorkingDirectory = "C:\Users\ritik\Tools\ModeSwitch"
$devShortcut.IconLocation = "C:\Users\ritik\Tools\ModeSwitch\assets\development.ico, 0"
$devShortcut.Description = "Quick switch to Development Profile"
$devShortcut.Save()

# 4. Direct Quick Switch: Everyday Mode Shortcut
$everydayShortcut = $WshShell.CreateShortcut((Join-Path $desktopPath "Switch to Everyday Mode.lnk"))
$everydayShortcut.TargetPath = "powershell.exe"
$everydayShortcut.Arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -Command `". 'C:\Users\ritik\Tools\ModeSwitch\core\ProfileEngine.ps1'; Apply-Profile -ProfileName 'Everyday' -Quiet`""
$everydayShortcut.WorkingDirectory = "C:\Users\ritik\Tools\ModeSwitch"
$everydayShortcut.IconLocation = "C:\Users\ritik\Tools\ModeSwitch\assets\everyday.ico, 0"
$everydayShortcut.Description = "Quick switch to Everyday Profile"
$everydayShortcut.Save()

Write-Host "Created Desktop shortcuts successfully."
