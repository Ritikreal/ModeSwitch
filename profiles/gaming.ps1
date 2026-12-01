# Gaming profile: performance/balanced power mode, Game Mode enabled, GameDVR suppressed, notifications optional.
param(
    [switch]$Quiet,
    [string]$ResolvedPowerMode = 'Performance',
    [string]$Notifications = 'FocusAssist',
    [int]$GameMode = 1,
    [int]$GameDVR = 0,
    [switch]$CloseOptionalApps = $false,
    [string[]]$ApprovedApps = @('Discord', 'Spotify')
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$logDir = Join-Path $root 'logs'
$logFile = Join-Path $logDir 'modeswitch.log'
if (-not (Test-Path -LiteralPath $logDir)) { New-Item -ItemType Directory -Path $logDir -Force | Out-Null }

. (Join-Path $root 'core\HardwareCapabilities.ps1')

function Write-ModeLog([string]$Message) {
    Add-Content -LiteralPath $logFile -Value "[$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')] [Gaming] $Message" -Encoding UTF8
    if (-not $Quiet) { Write-Host $Message }
}

try {
    Write-ModeLog "Applying Gaming profile (PowerMode=$ResolvedPowerMode, GameMode=$GameMode, GameDVR=$GameDVR)."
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

    if ($CloseOptionalApps -and $ApprovedApps) {
        $protected = @('ollama','ollama app','docker desktop','dockerd','com.docker.backend')
        foreach ($name in $ApprovedApps) {
            if ([string]::IsNullOrWhiteSpace($name)) { continue }
            $procName = ($name.Trim() -replace '\.exe$', '')
            if ($protected -contains $procName.ToLowerInvariant()) { continue }
            $processes = Get-Process -Name $procName -ErrorAction SilentlyContinue
            foreach ($process in $processes) {
                if ($process.MainWindowHandle -ne 0) {
                    [void]$process.CloseMainWindow()
                    Write-ModeLog "Sent graceful close request to $procName."
                }
            }
        }
    }

    Write-ModeLog "Gaming profile applied ($appliedPower). Security, drivers, Docker and Ollama remain untouched."
    return $true
} catch {
    Write-ModeLog "FAILED: $($_.Exception.Message)"
    return $false
}
