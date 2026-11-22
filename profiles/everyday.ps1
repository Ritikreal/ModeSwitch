# Profile 1: Everyday
# Purpose: Balanced power, normal Windows functionality, notifications enabled,
# safe baseline settings, Docker & Ollama off by default.

param(
    [switch]$Quiet
)

$ErrorActionPreference = 'SilentlyContinue'
$logFile = "C:\Users\ritik\Tools\ModeSwitch\logs\modeswitch.log"

function Write-ModeLog($msg) {
    $line = "[$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')] [Everyday] $msg"
    Add-Content -Path $logFile -Value $line -ErrorAction SilentlyContinue
    if (-not $Quiet) { Write-Host $line }
}

Write-ModeLog "Applying Everyday profile..."

# 1. Balanced Power Profile
try {
    # Ensure standard Balanced power scheme is active
    cmd.exe /c "powercfg /setactive 381b4222-f694-41f0-9685-ff5bb260df2e"
    Write-ModeLog "Power scheme set to Balanced (381b4222-f694-41f0-9685-ff5bb260df2e)"
} catch {
    Write-ModeLog "Power scheme notice: $($_.Exception.Message)"
}

# 2. Game Mode & GameDVR standard configuration
try {
    # Allow Game Mode
    Set-ItemProperty -Path "HKCU:\Software\Microsoft\GameBar" -Name "AllowAutoGameMode" -Value 1 -Type DWord
    # GameDVR background recording disabled to keep RAM and encoder bandwidth optimal
    Set-ItemProperty -Path "HKCU:\System\GameConfigStore" -Name "GameDVR_Enabled" -Value 0 -Type DWord
    Write-ModeLog "Game settings: Game Mode enabled, GameDVR background recording suppressed"
} catch {
    Write-ModeLog "Game settings update notice: $($_.Exception.Message)"
}

# 3. Notification Settings (Normal)
try {
    Set-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings" -Name "NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND" -Value 1 -Type DWord
    Write-ModeLog "Notifications: Sound & standard banners active"
} catch {}

# 4. WSL2 configuration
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
    Write-ModeLog "WSL2 memory cap set to 8GB with 8 vCPUs"
} catch {}

# 5. Restore any apps that were previously suspended during Gaming mode
$historyPath = "C:\Users\ritik\Tools\ModeSwitch\state_history.json"
if (Test-Path $historyPath) {
    try {
        $state = Get-Content $historyPath -Raw | ConvertFrom-Json
        if ($state.closedApps -and $state.closedApps.Count -gt 0) {
            Write-ModeLog "Found previously closed gaming apps to restore: $($state.closedApps -join ', ')"
            foreach ($app in $state.closedApps) {
                if ($app -eq "Discord") {
                    $discordExe = "$env:LOCALAPPDATA\Discord\Update.exe"
                    if (Test-Path $discordExe) {
                        Start-Process -FilePath $discordExe -ArgumentList "--processStart Discord.exe --process-start-args `"--start-inactive`"" -WindowStyle Hidden
                        Write-ModeLog "Restored Discord (background/inactive)"
                    }
                } elseif ($app -eq "Spotify") {
                    $spotifyExe = "$env:APPDATA\Spotify\Spotify.exe"
                    if (Test-Path $spotifyExe) {
                        Start-Process -FilePath $spotifyExe -ArgumentList "--autostart --minimized" -WindowStyle Hidden
                        Write-ModeLog "Restored Spotify (minimized)"
                    }
                }
            }
            # Clear closed apps list
            $state.closedApps = @()
            $state | ConvertTo-Json -Depth 5 | Set-Content -Path $historyPath -Force
        }
    } catch {
        Write-ModeLog "App restore notice: $($_.Exception.Message)"
    }
}

Write-ModeLog "Everyday profile applied successfully."
return $true
