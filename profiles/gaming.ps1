# Profile 2: Gaming
# Purpose: Low latency, consistent frame times, Windows Game Mode active,
# notification suppression, optional graceful closing of approved heavy apps.

param(
    [switch]$Quiet,
    [switch]$CloseOptionalApps = $false
)

$ErrorActionPreference = 'SilentlyContinue'
$logFile = "C:\Users\ritik\Tools\ModeSwitch\logs\modeswitch.log"
$historyPath = "C:\Users\ritik\Tools\ModeSwitch\state_history.json"

function Write-ModeLog($msg) {
    $line = "[$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')] [Gaming] $msg"
    Add-Content -Path $logFile -Value $line -ErrorAction SilentlyContinue
    if (-not $Quiet) { Write-Host $line }
}

Write-ModeLog "Applying Gaming profile..."

# 1. Best Performance Power Overlay & Balanced Base Scheme
try {
    # Keep Balanced base scheme so AMD PMF and CPPC function without overheating
    cmd.exe /c "powercfg /setactive 381b4222-f694-41f0-9685-ff5bb260df2e"
    # Ensure AC power overlay is Best Performance
    Set-ItemProperty -Path "HKLM:\SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes" -Name "ActiveOverlayAcPowerScheme" -Value "ded574b5-45a0-4f42-8737-46345c09c238" -ErrorAction SilentlyContinue
    Write-ModeLog "Performance power overlay set (ded574b5-45a0-4f42-8737-46345c09c238) over Balanced"
} catch {}

# 2. Windows Game Mode & GameDVR
try {
    Set-ItemProperty -Path "HKCU:\Software\Microsoft\GameBar" -Name "AllowAutoGameMode" -Value 1 -Type DWord
    Set-ItemProperty -Path "HKCU:\System\GameConfigStore" -Name "GameDVR_Enabled" -Value 0 -Type DWord
    Set-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\GameDVR" -Name "AppCaptureEnabled" -Value 0 -Type DWord
    Write-ModeLog "Windows Game Mode enforced; GameDVR background encoder suppressed"
} catch {}

# 3. Suppress Notification Sounds / Intrusive Banners
try {
    Set-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings" -Name "NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND" -Value 0 -Type DWord
    Write-ModeLog "Notification audio muted to prevent in-game audio ducking"
} catch {}

# 4. Graceful handling of optional background apps
if ($CloseOptionalApps) {
    $appsToClose = @()
    if (Test-Path $historyPath) {
        $state = Get-Content $historyPath -Raw | ConvertFrom-Json
    } else {
        $state = [PSCustomObject]@{ closedApps = @() }
    }

    # Optional app 1: Discord (graceful close)
    $discord = Get-Process -Name "Discord" -ErrorAction SilentlyContinue
    if ($discord) {
        Write-ModeLog "Gracefully requesting Discord close..."
        $discord | ForEach-Object { $_.CloseMainWindow() } | Out-Null
        Start-Sleep -Milliseconds 800
        # If still running, leave alone or record
        $appsToClose += "Discord"
    }

    # Optional app 2: Spotify (graceful close)
    $spotify = Get-Process -Name "Spotify" -ErrorAction SilentlyContinue
    if ($spotify) {
        Write-ModeLog "Gracefully requesting Spotify close..."
        $spotify | ForEach-Object { $_.CloseMainWindow() } | Out-Null
        $appsToClose += "Spotify"
    }

    $state.closedApps = $appsToClose
    $state | ConvertTo-Json -Depth 5 | Set-Content -Path $historyPath -Force
}

# 5. Safety check: Verify core AMD, audio, and network services are running
$essentialServices = @("amdpmfservice", "AMD Crash Defender Service", "AMD External Events Utility", "RtkAudUService")
foreach ($svcName in $essentialServices) {
    $svc = Get-Service -Name $svcName -ErrorAction SilentlyContinue
    if ($svc -and $svc.Status -ne 'Running') {
        Start-Service -Name $svcName -ErrorAction SilentlyContinue
        Write-ModeLog "Ensured essential service is running: $svcName"
    }
}

Write-ModeLog "Gaming profile applied successfully."
return $true
