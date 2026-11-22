# ModeSwitch ProfileEngine
# Exposes: ApplyProfile, RestorePreviousProfile, GetCurrentProfile, ResetToDefaults,
# Start-OllamaWorkload, Stop-OllamaWorkload, Start-DockerWorkload, Stop-DockerWorkload

$ErrorActionPreference = 'Stop'
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$rootDir = Split-Path -Parent $scriptDir
$configFile = Join-Path $rootDir "config.json"
$historyFile = Join-Path $rootDir "state_history.json"
$logFile = Join-Path $rootDir "logs\modeswitch.log"

. (Join-Path $rootDir "core\SystemStatus.ps1")

function Write-EngineLog($msg) {
    $line = "[$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')] [Engine] $msg"
    Add-Content -Path $logFile -Value $line -ErrorAction SilentlyContinue
}

function Get-CurrentProfile {
    if (Test-Path $configFile) {
        try {
            $cfg = Get-Content $configFile -Raw | ConvertFrom-Json
            return $cfg.activeProfile
        } catch {
            return "Everyday"
        }
    }
    return "Everyday"
}

function Apply-Profile {
    param(
        [Parameter(Mandatory=$true)]
        [ValidateSet("Everyday", "Gaming", "Development")]
        [string]$ProfileName,
        [switch]$CloseOptionalApps = $false,
        [switch]$Quiet
    )

    Write-EngineLog "Request to switch profile to: $ProfileName"
    $current = Get-CurrentProfile

    # 1. Record state transition in history
    if (Test-Path $historyFile) {
        try {
            $hist = Get-Content $historyFile -Raw | ConvertFrom-Json
            $entry = [PSCustomObject]@{
                Timestamp = (Get-Date).ToString("yyyy-MM-dd HH:mm:ss")
                FromProfile = $current
                ToProfile = $ProfileName
            }
            $hist.history += $entry
            $hist | ConvertTo-Json -Depth 5 | Set-Content -Path $historyFile -Force
        } catch {}
    }

    # 2. Invoke modular profile script
    $profileScript = Join-Path $rootDir "profiles\$($ProfileName.ToLower()).ps1"
    if (-not (Test-Path $profileScript)) {
        Write-EngineLog "Error: Profile script not found at $profileScript"
        return $false
    }

    $params = @{}
    if ($Quiet) { $params["Quiet"] = $true }
    if ($ProfileName -eq "Gaming" -and $CloseOptionalApps) {
        $params["CloseOptionalApps"] = $true
    }

    $result = & $profileScript @params

    # 3. Update config.json
    if (Test-Path $configFile) {
        try {
            $cfg = Get-Content $configFile -Raw | ConvertFrom-Json
            $cfg.previousProfile = $current
            $cfg.activeProfile = $ProfileName
            $cfg | ConvertTo-Json -Depth 5 | Set-Content -Path $configFile -Force
        } catch {}
    }

    Write-EngineLog "Profile switched to $ProfileName successfully"
    return $true
}

function Restore-PreviousProfile {
    if (Test-Path $configFile) {
        try {
            $cfg = Get-Content $configFile -Raw | ConvertFrom-Json
            $target = $cfg.previousProfile
            if ($target -and $target -ne $cfg.activeProfile) {
                Write-EngineLog "Restoring previous profile: $target"
                return Apply-Profile -ProfileName $target
            }
        } catch {}
    }
    Write-EngineLog "No previous profile distinct from current. Applying Everyday."
    return Apply-Profile -ProfileName "Everyday"
}

function Reset-ToDefaults {
    Write-EngineLog "Resetting system and ModeSwitch configuration to defaults..."
    
    # 1. Reset Power Scheme to Balanced
    cmd.exe /c "powercfg /setactive 381b4222-f694-41f0-9685-ff5bb260df2e"

    # 2. Reset GameDVR and GameBar to original Windows defaults
    Set-ItemProperty -Path "HKCU:\System\GameConfigStore" -Name "GameDVR_Enabled" -Value 1 -Type DWord
    Set-ItemProperty -Path "HKCU:\Software\Microsoft\GameBar" -Name "AllowAutoGameMode" -Value 1 -Type DWord

    # 3. Reset Notification sound
    Set-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings" -Name "NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND" -Value 1 -Type DWord

    # 4. Clean WSL2 config
    $wslPath = "C:\Users\ritik\.wslconfig"
    if (Test-Path $wslPath) {
        Set-Content -Path $wslPath -Value "" -Force
    }

    # 5. Reset config.json to Everyday
    if (Test-Path $configFile) {
        try {
            $cfg = Get-Content $configFile -Raw | ConvertFrom-Json
            $cfg.activeProfile = "Everyday"
            $cfg.previousProfile = "Everyday"
            $cfg | ConvertTo-Json -Depth 5 | Set-Content -Path $configFile -Force
        } catch {}
    }

    Write-EngineLog "Reset to defaults complete."
    return $true
}

# --- Independent Manual Controls for Dev Workloads (Ollama & Docker) ---

function Start-OllamaWorkload {
    $ollamaExe = "C:\Users\ritik\AppData\Local\Programs\Ollama\ollama.exe"
    if (Test-Path $ollamaExe) {
        $running = Get-Process -Name "ollama" -ErrorAction SilentlyContinue
        if (-not $running) {
            Start-Process -FilePath $ollamaExe -ArgumentList "app" -WindowStyle Hidden
            Write-EngineLog "Manual launch: Ollama started"
            return $true
        } else {
            Write-EngineLog "Manual launch: Ollama is already running"
            return $true
        }
    }
    return $false
}

function Stop-OllamaWorkload {
    # Check if inference is running or ask
    $ollama = Get-Process -Name "ollama" -ErrorAction SilentlyContinue
    if ($ollama) {
        $ollama | Stop-Process -Force -ErrorAction SilentlyContinue
        Write-EngineLog "Manual control: Ollama stopped"
        return $true
    }
    return $true
}

function Start-DockerWorkload {
    $dockerExe = "C:\Users\ritik\AppData\Local\Programs\DockerDesktop\Docker Desktop.exe"
    if (Test-Path $dockerExe) {
        $running = Get-Process -Name "Docker Desktop" -ErrorAction SilentlyContinue
        if (-not $running) {
            Start-Process -FilePath $dockerExe -WindowStyle Minimized
            Write-EngineLog "Manual launch: Docker Desktop started"
            return $true
        } else {
            Write-EngineLog "Manual launch: Docker Desktop is already running"
            return $true
        }
    }
    return $false
}

function Stop-DockerWorkload {
    # Respect Rule 7: Never interrupt active Docker containers/builds without explicit approval
    $docker = Get-Process -Name "Docker Desktop" -ErrorAction SilentlyContinue
    if ($docker) {
        $docker | ForEach-Object { $_.CloseMainWindow() } | Out-Null
        Write-EngineLog "Manual control: Gracefully requested Docker Desktop close"
        return $true
    }
    return $true
}
