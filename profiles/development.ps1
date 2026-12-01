# Development profile: balanced/efficiency power, dynamic tool/serial detection, manual Docker & Ollama.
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
    Add-Content -LiteralPath $logFile -Value "[$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')] [Development] $Message" -Encoding UTF8
    if (-not $Quiet) { Write-Host $Message }
}

try {
    Write-ModeLog "Applying Development profile (PowerMode=$ResolvedPowerMode, Notifications=$Notifications)."
    $appliedPower = Set-ModeSwitchPowerMode -PowerMode $ResolvedPowerMode

    $notificationPath = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings'
    if (-not (Test-Path -LiteralPath $notificationPath)) { New-Item -Path $notificationPath -Force | Out-Null }
    $soundVal = if ($Notifications -eq 'FocusAssist') { 0 } else { 1 }
    Set-ItemProperty -LiteralPath $notificationPath -Name 'NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND' -Value $soundVal -Type DWord

    $tools = @(Get-ModeSwitchInstalledDevTools)
    Write-ModeLog ("Detected dev tools: " + $(if ($tools.Count -gt 0) { $tools -join ', ' } else { 'none' }))

    $ports = @()
    try { $ports = @([System.IO.Ports.SerialPort]::GetPortNames() | Sort-Object) } catch { }
    if ($ports.Count -gt 0) {
        Write-ModeLog ("Active serial ports detected: " + ($ports -join ', '))
    } else {
        Write-ModeLog 'No active serial COM ports currently connected. No drivers or devices modified.'
    }

    # Docker and Ollama remain off unless explicitly started by the user.
    Write-ModeLog "Development profile applied ($appliedPower). Docker and Ollama were left untouched."
    return $true
} catch {
    Write-ModeLog "FAILED: $($_.Exception.Message)"
    return $false
}
