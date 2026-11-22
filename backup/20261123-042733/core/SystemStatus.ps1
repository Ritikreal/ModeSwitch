# ModeSwitch System Status Inspector
$ErrorActionPreference = 'SilentlyContinue'

function Get-ModeSwitchSystemStatus {
    $status = [PSCustomObject]@{
        Timestamp          = (Get-Date).ToString("yyyy-MM-dd HH:mm:ss")
        ActiveProfile      = "Unknown"
        PowerScheme        = "Balanced"
        PowerOverlay       = "Unknown"
        GameMode           = $false
        GameDVR            = $true
        OllamaRunning      = $false
        DockerRunning      = $false
        COM3Available      = $false
        WSLMemoryLimit     = "Default"
        RAM_Usage_MB       = 0
        RAM_Total_MB       = 0
        RAM_Percent        = 0
    }

    # 1. Config file check
    $configPath = "C:\Users\ritik\Tools\ModeSwitch\config.json"
    if (Test-Path $configPath) {
        try {
            $cfg = Get-Content $configPath -Raw | ConvertFrom-Json
            $status.ActiveProfile = $cfg.activeProfile
            $status.WSLMemoryLimit = $cfg.wslMemoryLimit
        } catch {}
    }

    # 2. RAM metrics
    try {
        $os = Get-CimInstance Win32_OperatingSystem
        $totalMB = [math]::Round($os.TotalVisibleMemorySize / 1024, 0)
        $freeMB = [math]::Round($os.FreePhysicalMemory / 1024, 0)
        $usedMB = $totalMB - $freeMB
        $status.RAM_Total_MB = $totalMB
        $status.RAM_Usage_MB = $usedMB
        $status.RAM_Percent = [math]::Round(($usedMB / $totalMB) * 100, 1)
    } catch {}

    # 3. GameDVR & Game Mode
    try {
        $gdvr = (Get-ItemProperty 'HKCU:\System\GameConfigStore' -Name 'GameDVR_Enabled' -ErrorAction SilentlyContinue).GameDVR_Enabled
        $status.GameDVR = ($gdvr -eq 1)
    } catch {}

    try {
        $gm = (Get-ItemProperty 'HKCU:\Software\Microsoft\GameBar' -Name 'AllowAutoGameMode' -ErrorAction SilentlyContinue).AllowAutoGameMode
        $status.GameMode = ($gm -ne 0)
    } catch {}

    # 4. Ollama & Docker Status
    $status.OllamaRunning = [bool](Get-Process -Name "ollama" -ErrorAction SilentlyContinue)
    $dockerProcs = Get-Process -Name "Docker Desktop", "dockerd", "com.docker.backend" -ErrorAction SilentlyContinue
    $status.DockerRunning = [bool]$dockerProcs

    # 5. COM3 Port Status
    try {
        $comDevice = Get-PnpDevice -Class 'Ports' -ErrorAction SilentlyContinue | Where-Object { $_.FriendlyName -like "*COM3*" }
        if ($comDevice) {
            $status.COM3Available = ($comDevice.Status -in @("OK", "Unknown"))
        }
    } catch {}

    return $status
}
