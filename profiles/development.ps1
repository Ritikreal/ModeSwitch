# Development profile: keep the machine balanced and verify the ESP32 serial port.
param([switch]$Quiet)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$logDir = Join-Path $root 'logs'
$logFile = Join-Path $logDir 'modeswitch.log'
if (-not (Test-Path $logDir)) { New-Item -ItemType Directory -Path $logDir -Force | Out-Null }

function Write-ModeLog([string]$Message) {
    Add-Content -LiteralPath $logFile -Value "[$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')] [Development] $Message"
    if (-not $Quiet) { Write-Host $Message }
}

try {
    Write-ModeLog 'Applying Development profile.'
    & powercfg.exe /setactive 381b4222-f694-41f0-9685-ff5bb260df2e
    if ($LASTEXITCODE -ne 0) { throw 'Windows could not activate the Balanced power plan.' }

    $comDevice = Get-PnpDevice -Class 'Ports' -ErrorAction SilentlyContinue |
        Where-Object { $_.FriendlyName -match '\(COM3\)' -and $_.Status -eq 'OK' } |
        Select-Object -First 1
    if ($comDevice) {
        Write-ModeLog "ESP32 serial device detected: $($comDevice.FriendlyName)."
    } else {
        Write-ModeLog 'COM3 is not currently detected. No serial device or driver was changed.'
    }

    # Docker and Ollama remain in their existing state. They are never auto-started
    # or terminated by a profile switch.
    Write-ModeLog 'Development profile applied. Docker and Ollama were left untouched.'
    return $true
} catch {
    Write-ModeLog "FAILED: $($_.Exception.Message)"
    return $false
}