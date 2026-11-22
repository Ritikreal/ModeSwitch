# Gaming profile: use the Balanced base plan and reduce avoidable interruptions.
param(
    [switch]$Quiet,
    [switch]$CloseOptionalApps = $false
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$logDir = Join-Path $root 'logs'
$logFile = Join-Path $logDir 'modeswitch.log'
if (-not (Test-Path $logDir)) { New-Item -ItemType Directory -Path $logDir -Force | Out-Null }

function Write-ModeLog([string]$Message) {
    Add-Content -LiteralPath $logFile -Value "[$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')] [Gaming] $Message"
    if (-not $Quiet) { Write-Host $Message }
}

try {
    Write-ModeLog 'Applying Gaming profile.'
    & powercfg.exe /setactive 381b4222-f694-41f0-9685-ff5bb260df2e
    if ($LASTEXITCODE -ne 0) { throw 'Windows could not activate the Balanced power plan.' }

    $gameBarPath = 'HKCU:\Software\Microsoft\GameBar'
    $gameConfigPath = 'HKCU:\System\GameConfigStore'
    $gameDvrPath = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\GameDVR'
    foreach ($path in @($gameBarPath,$gameConfigPath,$gameDvrPath)) {
        if (-not (Test-Path $path)) { New-Item -Path $path -Force | Out-Null }
    }
    Set-ItemProperty -Path $gameBarPath -Name 'AllowAutoGameMode' -Value 1 -Type DWord
    Set-ItemProperty -Path $gameConfigPath -Name 'GameDVR_Enabled' -Value 0 -Type DWord
    Set-ItemProperty -Path $gameDvrPath -Name 'AppCaptureEnabled' -Value 0 -Type DWord

    $notificationPath = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings'
    if (-not (Test-Path $notificationPath)) { New-Item -Path $notificationPath -Force | Out-Null }
    Set-ItemProperty -Path $notificationPath -Name 'NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND' -Value 0 -Type DWord

    if ($CloseOptionalApps) {
        foreach ($name in @('Discord','Spotify')) {
            $processes = Get-Process -Name $name -ErrorAction SilentlyContinue
            foreach ($process in $processes) {
                if ($process.MainWindowHandle -ne 0) {
                    [void]$process.CloseMainWindow()
                    Write-ModeLog "Sent graceful close request to $name."
                }
            }
        }
    }

    # Do not alter services, AMD power management, Defender, Firewall, or drivers.
    Write-ModeLog 'Gaming profile applied. Core services and security settings were left untouched.'
    return $true
} catch {
    Write-ModeLog "FAILED: $($_.Exception.Message)"
    return $false
}