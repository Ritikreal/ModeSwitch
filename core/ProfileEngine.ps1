# ModeSwitch ProfileEngine
# Applies a profile only when its script completes successfully and verifies its result.

$ErrorActionPreference = 'Stop'
$script:ModeSwitchRoot = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$script:ConfigFile = Join-Path $script:ModeSwitchRoot 'config.json'
$script:HistoryFile = Join-Path $script:ModeSwitchRoot 'state_history.json'
$script:LogDirectory = Join-Path $script:ModeSwitchRoot 'logs'
$script:LogFile = Join-Path $script:LogDirectory 'modeswitch.log'

. (Join-Path $script:ModeSwitchRoot 'core\SystemStatus.ps1')

function Write-EngineLog {
    param([string]$Message)
    try {
        if (-not (Test-Path $script:LogDirectory)) {
            New-Item -ItemType Directory -Path $script:LogDirectory -Force | Out-Null
        }
        Add-Content -Path $script:LogFile -Value "[$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')] [Engine] $Message"
    } catch { }
}

function Get-CurrentProfile {
    try {
        if (-not (Test-Path $script:ConfigFile)) { return 'Unknown' }
        $cfg = Get-Content -LiteralPath $script:ConfigFile -Raw | ConvertFrom-Json -ErrorAction Stop
        if ($cfg.activeProfile -in @('Everyday','Gaming','Development')) { return [string]$cfg.activeProfile }
    } catch { }
    return 'Unknown'
}

function Add-ProfileHistory {
    param([string]$FromProfile, [string]$ToProfile)
    try {
        $history = [PSCustomObject]@{ history = @() }
        if (Test-Path $script:HistoryFile) {
            $existing = Get-Content -LiteralPath $script:HistoryFile -Raw | ConvertFrom-Json -ErrorAction Stop
            if ($existing.history) { $history.history = @($existing.history) }
            if ($existing.PSObject.Properties['closedApps']) {
                $history | Add-Member -NotePropertyName closedApps -NotePropertyValue @($existing.closedApps) -Force
            }
        }
        $history.history += [PSCustomObject]@{
            Timestamp = (Get-Date).ToString('o')
            FromProfile = $FromProfile
            ToProfile = $ToProfile
        }
        $temp = $script:HistoryFile + '.tmp'
        $history | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $temp -Encoding UTF8
        Move-Item -LiteralPath $temp -Destination $script:HistoryFile -Force
    } catch {
        Write-EngineLog "History write warning: $($_.Exception.Message)"
    }
}

function Apply-Profile {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory=$true)]
        [ValidateSet('Everyday','Gaming','Development')]
        [string]$ProfileName,
        [switch]$CloseOptionalApps,
        [switch]$Quiet
    )

    $current = Get-CurrentProfile
    $profileScript = Join-Path (Join-Path $script:ModeSwitchRoot 'profiles') ($ProfileName.ToLowerInvariant() + '.ps1')
    if (-not (Test-Path -LiteralPath $profileScript)) {
        Write-EngineLog "FAILED: profile script missing: $profileScript"
        return $false
    }

    Write-EngineLog "Applying $ProfileName (current: $current)"
    try {
        $params = @{ Quiet = [bool]$Quiet }
        if ($ProfileName -eq 'Gaming') { $params.CloseOptionalApps = [bool]$CloseOptionalApps }
        $output = @(& $profileScript @params 2>&1)
        if ($output | Where-Object { $_ -is [System.Management.Automation.ErrorRecord] }) {
            throw (($output | Where-Object { $_ -is [System.Management.Automation.ErrorRecord] } | Out-String).Trim())
        }
        $falseResult = @($output | Where-Object { $_ -eq $false })
        if ($falseResult.Count -gt 0 -or ($output.Count -gt 0 -and $output[-1] -ne $true)) {
            throw 'Profile script did not return an explicit success value.'
        }

        if (-not (Test-Path -LiteralPath $script:ConfigFile)) {
            throw 'config.json is missing; refusing to report a successful switch.'
        }
        $cfg = Get-Content -LiteralPath $script:ConfigFile -Raw | ConvertFrom-Json -ErrorAction Stop
        $cfg.previousProfile = $current
        $cfg.activeProfile = $ProfileName
        $tempConfig = $script:ConfigFile + '.tmp'
        $cfg | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $tempConfig -Encoding UTF8
        Move-Item -LiteralPath $tempConfig -Destination $script:ConfigFile -Force

        Add-ProfileHistory -FromProfile $current -ToProfile $ProfileName
        Write-EngineLog "SUCCESS: $ProfileName applied and config updated."
        return $true
    } catch {
        Write-EngineLog "FAILED: $ProfileName was not committed: $($_.Exception.Message)"
        return $false
    }
}

function Restore-PreviousProfile {
    try {
        $cfg = Get-Content -LiteralPath $script:ConfigFile -Raw | ConvertFrom-Json -ErrorAction Stop
        $target = [string]$cfg.previousProfile
        if ($target -in @('Everyday','Gaming','Development') -and $target -ne $cfg.activeProfile) {
            return Apply-Profile -ProfileName $target
        }
    } catch { Write-EngineLog "Restore previous profile failed: $($_.Exception.Message)" }
    return $false
}

function Reset-ToDefaults {
    # No reliable baseline snapshot exists. Never overwrite user registry values,
    # power settings, or ~/.wslconfig with guessed defaults.
    Write-EngineLog 'Reset cancelled: no captured baseline is available. No Windows settings were changed.'
    return $false
}

function Start-OllamaWorkload {
    $command = Get-Command 'ollama.exe' -ErrorAction SilentlyContinue
    if (-not $command) {
        $candidate = Join-Path $env:LOCALAPPDATA 'Programs\Ollama\ollama.exe'
        if (Test-Path $candidate) { $exe = $candidate } else { return $false }
    } else { $exe = $command.Source }
    try {
        if (-not (Get-Process -Name 'ollama' -ErrorAction SilentlyContinue)) {
            Start-Process -FilePath $exe -ArgumentList 'app' -WindowStyle Hidden
        }
        Write-EngineLog 'Ollama launch requested by user.'
        return $true
    } catch { Write-EngineLog "Ollama launch failed: $($_.Exception.Message)"; return $false }
}

function Stop-OllamaWorkload {
    # Do not force-kill Ollama: it may be serving an active model request.
    $processes = Get-Process -Name 'ollama' -ErrorAction SilentlyContinue
    if (-not $processes) { return $true }
    foreach ($process in $processes) {
        try { if ($process.MainWindowHandle -ne 0) { [void]$process.CloseMainWindow() } } catch { }
    }
    Write-EngineLog 'Sent graceful close request to Ollama; active background services may remain.'
    return $true
}

function Start-DockerWorkload {
    $candidates = @(
        (Join-Path $env:ProgramFiles 'Docker\Docker\Docker Desktop.exe'),
        (Join-Path $env:LOCALAPPDATA 'Programs\DockerDesktop\Docker Desktop.exe')
    )
    $exe = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $exe) { return $false }
    try {
        if (-not (Get-Process -Name 'Docker Desktop' -ErrorAction SilentlyContinue)) {
            Start-Process -FilePath $exe -WindowStyle Minimized
        }
        Write-EngineLog 'Docker Desktop launch requested by user.'
        return $true
    } catch { Write-EngineLog "Docker launch failed: $($_.Exception.Message)"; return $false }
}

function Stop-DockerWorkload {
    $processes = Get-Process -Name 'Docker Desktop' -ErrorAction SilentlyContinue
    if (-not $processes) { return $true }
    foreach ($process in $processes) {
        try { if ($process.MainWindowHandle -ne 0) { [void]$process.CloseMainWindow() } } catch { }
    }
    Write-EngineLog 'Sent graceful close request to Docker Desktop. Containers are not force-stopped.'
    return $true
}
