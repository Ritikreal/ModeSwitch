# ModeSwitch System Status Inspector
$ErrorActionPreference = 'SilentlyContinue'

$script:ModeSwitchStatusRoot = Split-Path -Parent $PSScriptRoot
$script:ModeSwitchStatusConfig = Join-Path $script:ModeSwitchStatusRoot 'config.json'

function Get-ModeSwitchSystemStatus {
    $status = [PSCustomObject]@{
        Timestamp = (Get-Date).ToString('o')
        ActiveProfile = 'Unknown'
        PowerScheme = 'Unknown'
        GameMode = $false
        GameDVR = $null
        OllamaRunning = $false
        DockerRunning = $false
        COM3Available = $false
        RAM_Usage_MB = 0
        RAM_Total_MB = 0
        RAM_Percent = 0
    }

    try {
        if (Test-Path -LiteralPath $script:ModeSwitchStatusConfig) {
            $cfg = Get-Content -LiteralPath $script:ModeSwitchStatusConfig -Raw | ConvertFrom-Json
            if ($cfg.activeProfile) { $status.ActiveProfile = [string]$cfg.activeProfile }
        }
    } catch { }

    try {
        $scheme = (& powercfg.exe /getactivescheme 2>$null | Out-String).Trim()
        if ($scheme) { $status.PowerScheme = $scheme }
    } catch { }

    try {
        $os = Get-CimInstance Win32_OperatingSystem
        $totalMB = [math]::Round($os.TotalVisibleMemorySize / 1024, 0)
        $freeMB = [math]::Round($os.FreePhysicalMemory / 1024, 0)
        $usedMB = [math]::Max(0, $totalMB - $freeMB)
        $status.RAM_Total_MB = $totalMB
        $status.RAM_Usage_MB = $usedMB
        if ($totalMB -gt 0) { $status.RAM_Percent = [math]::Round(($usedMB / $totalMB) * 100, 1) }
    } catch { }

    try {
        $gdvr = (Get-ItemProperty 'HKCU:\System\GameConfigStore' -Name 'GameDVR_Enabled' -ErrorAction SilentlyContinue).GameDVR_Enabled
        if ($null -ne $gdvr) { $status.GameDVR = ($gdvr -eq 1) }
    } catch { }

    try {
        $gm = (Get-ItemProperty 'HKCU:\Software\Microsoft\GameBar' -Name 'AllowAutoGameMode' -ErrorAction SilentlyContinue).AllowAutoGameMode
        $status.GameMode = ($gm -ne 0)
    } catch { }

    $status.OllamaRunning = [bool](Get-Process -Name 'ollama' -ErrorAction SilentlyContinue)
    $dockerProcs = Get-Process -Name 'Docker Desktop','dockerd','com.docker.backend' -ErrorAction SilentlyContinue
    $status.DockerRunning = [bool]$dockerProcs

    try {
        $comDevice = Get-PnpDevice -Class 'Ports' -ErrorAction SilentlyContinue |
            Where-Object { $_.FriendlyName -match '\(COM3\)' -and $_.Status -eq 'OK' } |
            Select-Object -First 1
        $status.COM3Available = ($null -ne $comDevice)
    } catch { }

    return $status
}
