$ErrorActionPreference = 'Stop'

$rootDir = $PSScriptRoot
$exePath = Join-Path $rootDir 'ModeSwitch.exe'
$enginePath = Join-Path $rootDir 'core\ProfileEngine.ps1'
$assetsDir = Join-Path $rootDir 'assets'

$desktopPath = [Environment]::GetFolderPath([Environment+SpecialFolder]::Desktop)
if ([string]::IsNullOrWhiteSpace($desktopPath)) {
    $desktopPath = Join-Path $env:USERPROFILE 'Desktop'
}
if (-not (Test-Path -LiteralPath $desktopPath)) {
    throw "Desktop folder not found: $desktopPath"
}

$wsh = New-Object -ComObject WScript.Shell

function Set-ModeShortcut {
    param(
        [string]$ShortcutName,
        [string]$TargetPath,
        [string]$Arguments,
        [string]$IconPath,
        [string]$Description
    )
    $lnk = $wsh.CreateShortcut((Join-Path $desktopPath $ShortcutName))
    $lnk.TargetPath = $TargetPath
    $lnk.Arguments = $Arguments
    $lnk.WorkingDirectory = $rootDir
    if (Test-Path -LiteralPath $IconPath) {
        $lnk.IconLocation = "$IconPath, 0"
    }
    $lnk.Description = $Description
    $lnk.Save()
}

Set-ModeShortcut -ShortcutName 'ModeSwitch.lnk' `
    -TargetPath $exePath `
    -Arguments '' `
    -IconPath (Join-Path $assetsDir 'everyday.ico') `
    -Description 'ModeSwitch - Windows Profile and Power Manager'

foreach ($entry in @(
    @{ Name = 'Everyday'; Icon = 'everyday.ico' },
    @{ Name = 'Gaming'; Icon = 'gaming.ico' },
    @{ Name = 'Development'; Icon = 'development.ico' },
    @{ Name = 'Custom'; Icon = 'custom.ico' }
)) {
    $cmd = "& { . '$($enginePath.Replace("'", "''"))'; Apply-Profile -ProfileName '$($entry.Name)' -Quiet | Out-Null }"
    $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($cmd))
    Set-ModeShortcut -ShortcutName "Switch to $($entry.Name) Mode.lnk" `
        -TargetPath 'powershell.exe' `
        -Arguments "-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -EncodedCommand $encoded" `
        -IconPath (Join-Path $assetsDir $entry.Icon) `
        -Description "Quick switch to $($entry.Name) Profile"
}

Write-Host "Updated Desktop shortcuts in $desktopPath -> $rootDir"
