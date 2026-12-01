# ModeSwitch System Status Inspector
# Uses Win32/.NET APIs with safe fallbacks so restricted environments never crash.
$ErrorActionPreference = 'SilentlyContinue'

$script:ModeSwitchStatusRoot = Split-Path -Parent $PSScriptRoot
$script:ModeSwitchStatusConfig = Join-Path $script:ModeSwitchStatusRoot 'config.json'

. (Join-Path $PSScriptRoot 'HardwareCapabilities.ps1')

function Get-SafeServiceStatusText {
    param([string]$Name)
    try {
        $svc = Get-Service -Name $Name -ErrorAction Stop
        return [string]$svc.Status
    } catch {
        return 'Unavailable'
    }
}

function Get-ModeSwitchSystemStatus {
    $caps = Get-ModeSwitchCapabilities
    $mem = [ModeSwitchNativePS]::GetMemoryMb()
    $ramUsed = $mem[0]
    $ramTotal = $mem[1]
    $ramPct = if ($ramTotal -gt 0) { [math]::Round(($ramUsed / $ramTotal) * 100, 1) } else { 0 }

    $activeProfile = 'Unknown'
    try {
        if (Test-Path -LiteralPath $script:ModeSwitchStatusConfig) {
            $cfg = Get-Content -LiteralPath $script:ModeSwitchStatusConfig -Raw | ConvertFrom-Json
            if ($cfg.activeProfile) { $statusProfile = [string]$cfg.activeProfile; $activeProfile = $statusProfile }
        }
    } catch { }

    $overlayGuid = [ModeSwitchNativePS]::GetActiveOverlayGuid()
    $overlayLabel = switch ($overlayGuid) {
        ([ModeSwitchNativePS]::OverlayEfficiency.ToString())  { 'BatterySaver'; break }
        ([ModeSwitchNativePS]::OverlayPerformance.ToString()) { 'Performance'; break }
        ([ModeSwitchNativePS]::OverlayBalanced.ToString())    { 'Balanced'; break }
        default { if ($overlayGuid) { $overlayGuid } else { 'Unknown' } }
    }

    $gameDvr = $null
    try {
        $gdvr = (Get-ItemProperty 'HKCU:\System\GameConfigStore' -Name 'GameDVR_Enabled' -ErrorAction Stop).GameDVR_Enabled
        if ($null -ne $gdvr) { $gameDvr = ($gdvr -eq 1) }
    } catch { }

    $gameMode = $null
    try {
        $gm = (Get-ItemProperty 'HKCU:\Software\Microsoft\GameBar' -Name 'AllowAutoGameMode' -ErrorAction Stop).AllowAutoGameMode
        if ($null -ne $gm) { $gameMode = ($gm -ne 0) }
    } catch { }

    $notifSound = $null
    try {
        $ns = (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings' -Name 'NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND' -ErrorAction Stop).NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND
        if ($null -ne $ns) { $notifSound = ($ns -ne 0) }
    } catch { }

    $ollamaRunning = [bool](Get-Process -Name 'ollama','ollama app' -ErrorAction SilentlyContinue)
    $dockerRunning = [bool](Get-Process -Name 'Docker Desktop','dockerd','com.docker.backend' -ErrorAction SilentlyContinue)

    $comPorts = @($caps.ActiveComPorts)
    if ($comPorts.Count -eq 0) {
        try {
            $pnpPorts = @(Get-PnpDevice -Class 'Ports' -ErrorAction Stop | Where-Object { $_.Status -eq 'OK' } | Select-Object -ExpandProperty FriendlyName)
            if ($pnpPorts.Count -gt 0) { $comPorts = $pnpPorts }
        } catch { }
    }

    return [PSCustomObject]@{
        Timestamp         = (Get-Date).ToString('o')
        ActiveProfile     = $activeProfile
        PowerSource       = [ModeSwitchNativePS]::GetPowerSource()
        BatteryPercent    = [ModeSwitchNativePS]::GetBatteryPercent()
        PowerSchemeGuid   = [ModeSwitchNativePS]::GetActiveSchemeGuid()
        PowerMode         = $overlayLabel
        DisplayMode       = "$($caps.DisplayWidth)x$($caps.DisplayHeight)"
        RefreshRateHz     = $caps.CurrentRefreshRateHz
        SupportedRatesHz  = $caps.SupportedRefreshRates
        GameMode          = $gameMode
        GameDVR           = $gameDvr
        NotificationSound = $notifSound
        OllamaInstalled   = ($caps.InstalledDevTools -contains 'Ollama')
        OllamaRunning     = $ollamaRunning
        DockerInstalled   = ($caps.InstalledDevTools -contains 'Docker')
        DockerRunning     = $dockerRunning
        InstalledDevTools = $caps.InstalledDevTools
        ActiveComPorts    = $comPorts
        COM3Available     = [bool]($comPorts | Where-Object { $_ -match 'COM3' })
        RAM_Usage_MB      = $ramUsed
        RAM_Total_MB      = $ramTotal
        RAM_Percent       = $ramPct
        IsAtlasOS         = $caps.IsAtlasOS
        DefenderStatus    = (Get-SafeServiceStatusText 'WinDefend')
        FirewallStatus    = (Get-SafeServiceStatusText 'mpssvc')
        UpdateStatus      = (Get-SafeServiceStatusText 'wuauserv')
        AmdPmfStatus      = (Get-SafeServiceStatusText 'amdpmfservice')
    }
}
