# Everyday profile: restore a predictable baseline without changing developer tooling.
param([switch]$Quiet)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$logDir = Join-Path $root 'logs'
$logFile = Join-Path $logDir 'modeswitch.log'
if (-not (Test-Path $logDir)) { New-Item -ItemType Directory -Path $logDir -Force | Out-Null }

function Write-ModeLog([string]$Message) {
    Add-Content -LiteralPath $logFile -Value "[$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')] [Everyday] $Message"
    if (-not $Quiet) { Write-Host $Message }
}

try {
    Write-ModeLog 'Applying Everyday profile.'
    & powercfg.exe /setactive 381b4222-f694-41f0-9685-ff5bb260df2e
    if ($LASTEXITCODE -ne 0) { throw 'Windows could not activate the Balanced power plan.' }

    $notificationPath = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings'
    if (-not (Test-Path $notificationPath)) { New-Item -Path $notificationPath -Force | Out-Null }
    Set-ItemProperty -Path $notificationPath -Name 'NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND' -Value 1 -Type DWord

    # Everyday intentionally leaves WSL, GameDVR, security, services, and startup
    # workloads alone. A profile switch must not rewrite unrelated user settings.
    Write-ModeLog 'Everyday profile applied. WSL, GameDVR, security and background workloads were left unchanged.'
    return $true
} catch {
    Write-ModeLog "FAILED: $($_.Exception.Message)"
    return $false
}