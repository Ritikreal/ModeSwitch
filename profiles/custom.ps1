# Custom profile: applies user-defined AC/DC power, notification, and gaming preferences safely.
param(
    [switch]$Quiet,
    [string]$ResolvedPowerMode = 'Balanced',
    [string]$Notifications = 'Normal',
    [int]$GameMode = 1,
    [int]$GameDVR = 1
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$logDir = Join-Path $root 'logs'
$logFile = Join-Path $logDir 'modeswitch.log'
if (-not (Test-Path -LiteralPath $logDir)) { New-Item -ItemType Directory -Path $logDir -Force | Out-Null }

. (Join-Path $root 'core\HardwareCapabilities.ps1')

function Write-ModeLog([string]$Message) {
    Add-Content -LiteralPath $logFile -Value "[$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')] [Custom] $Message" -Encoding UTF8
    if (-not $Quiet) { Write-Host $Message }
}

try {
    Write-ModeLog "Applying Custom profile (PowerMode=$ResolvedPowerMode, GameMode=$GameMode, GameDVR=$GameDVR, Notifications=$Notifications)."
    $appliedPower = Set-ModeSwitchPowerMode -PowerMode $ResolvedPowerMode

    $gameBarPath = 'HKCU:\Software\Microsoft\GameBar'
    $gameConfigPath = 'HKCU:\System\GameConfigStore'
    $gameDvrPath = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\GameDVR'
    foreach ($path in @($gameBarPath, $gameConfigPath, $gameDvrPath)) {
        if (-not (Test-Path -LiteralPath $path)) { New-Item -Path $path -Force | Out-Null }
    }
    Set-ItemProperty -LiteralPath $gameBarPath -Name 'AllowAutoGameMode' -Value $GameMode -Type DWord
    Set-ItemProperty -LiteralPath $gameConfigPath -Name 'GameDVR_Enabled' -Value $GameDVR -Type DWord
    Set-ItemProperty -LiteralPath $gameDvrPath -Name 'AppCaptureEnabled' -Value $GameDVR -Type DWord

    $notificationPath = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings'
    if (-not (Test-Path -LiteralPath $notificationPath)) { New-Item -Path $notificationPath -Force | Out-Null }
    $soundVal = if ($Notifications -eq 'FocusAssist') { 0 } else { 1 }
    Set-ItemProperty -LiteralPath $notificationPath -Name 'NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND' -Value $soundVal -Type DWord

    Write-ModeLog "Custom profile applied ($appliedPower). Security, services, Docker and Ollama remain untouched."
    return $true
} catch {
    Write-ModeLog "FAILED: $($_.Exception.Message)"
    return $false
}
