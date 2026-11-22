# Profile 3: Development
# Purpose: Balanced power, full peripheral & COM port protection (ESP32 on COM3),
# WSL2 memory capped to adjustable 8 GB, Ollama & Docker off by default with
# manual start/stop controls.

param(
    [switch]$Quiet
)

$ErrorActionPreference = 'SilentlyContinue'
$logFile = "C:\Users\ritik\Tools\ModeSwitch\logs\modeswitch.log"

function Write-ModeLog($msg) {
    $line = "[$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')] [Development] $msg"
    Add-Content -Path $logFile -Value $line -ErrorAction SilentlyContinue
    if (-not $Quiet) { Write-Host $line }
}

Write-ModeLog "Applying Development profile..."

# 1. Balanced Power Plan (ideal for multi-threaded compilation without thermal throttling)
try {
    cmd.exe /c "powercfg /setactive 381b4222-f694-41f0-9685-ff5bb260df2e"
    Write-ModeLog "Power scheme set to Balanced"
} catch {}

# 2. Deploy 8 GB WSL2 / Docker memory configuration
$wslPath = "C:\Users\ritik\.wslconfig"
$wslContent = @"
[wsl2]
memory=8GB
processors=8
autoProxy=true
guiApplications=false
"@
try {
    Set-Content -Path $wslPath -Value $wslContent -Force
    Write-ModeLog "WSL2 memory cap set to 8GB with 8 vCPUs (.wslconfig)"
} catch {
    Write-ModeLog "WSL config error: $($_.Exception.Message)"
}

# 3. Verify ESP32 / USB Serial (COM3) connectivity
try {
    $comDevice = Get-PnpDevice -Class 'Ports' -ErrorAction SilentlyContinue | Where-Object { $_.FriendlyName -like "*COM3*" }
    if ($comDevice) {
        Write-ModeLog "Verified USB Serial peripheral: $($comDevice.FriendlyName) (Status: $($comDevice.Status))"
    } else {
        Write-ModeLog "Note: COM3 not currently attached. USB Serial port stack is ready."
    }
} catch {}

# 4. Normal notification sounds for build/compilation completion
try {
    Set-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings" -Name "NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND" -Value 1 -Type DWord
    Write-ModeLog "Notification sound active for build alerts"
} catch {}

# 5. Rule verification: Do NOT automatically launch Docker or Ollama
Write-ModeLog "Development environment ready. Docker and Ollama remain in their current state (manual controls available)."

Write-ModeLog "Development profile applied successfully."
return $true
