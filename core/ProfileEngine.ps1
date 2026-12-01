# ModeSwitch ProfileEngine
# Applies profiles safely, preserves baseline & backups, and verifies results honestly.

$ErrorActionPreference = 'Stop'
$script:ModeSwitchRoot = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$script:ConfigFile = Join-Path $script:ModeSwitchRoot 'config.json'
$script:HistoryFile = Join-Path $script:ModeSwitchRoot 'state_history.json'
$script:BackupDir = Join-Path $script:ModeSwitchRoot 'backups'
$script:OriginalBaselineFile = Join-Path $script:BackupDir 'original_baseline.json'
$script:LogDirectory = Join-Path $script:ModeSwitchRoot 'logs'
$script:LogFile = Join-Path $script:LogDirectory 'modeswitch.log'

. (Join-Path $script:ModeSwitchRoot 'core\SystemStatus.ps1')

function Write-EngineLog {
    param([string]$Message)
    try {
        if (-not (Test-Path -LiteralPath $script:LogDirectory)) {
            New-Item -ItemType Directory -Path $script:LogDirectory -Force | Out-Null
        }
        Add-Content -LiteralPath $script:LogFile -Value "[$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')] [Engine] $Message" -Encoding UTF8
    } catch { }
}

function Save-JsonAtomic {
    param(
        [Parameter(Mandatory = $true)][string]$Path,
        [Parameter(Mandatory = $true)]$Data
    )
    $dir = Split-Path -Parent $Path
    if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
    $tmp = $Path + '.tmp'
    $json = $Data | ConvertTo-Json -Depth 10
    [System.IO.File]::WriteAllText($tmp, $json, [System.Text.UTF8Encoding]::new($false))
    Move-Item -LiteralPath $tmp -Destination $Path -Force
}

function Read-SafeRegDword {
    param([string]$Path, [string]$Name)
    $result = @{ Existed = $false; Value = 0 }
    try {
        if (Test-Path -LiteralPath $Path) {
            $item = Get-ItemProperty -LiteralPath $Path -Name $Name -ErrorAction Stop
            if ($null -ne $item.$Name) {
                $result.Existed = $true
                $result.Value = [int]$item.$Name
            }
        }
    } catch { }
    return $result
}

function Capture-BaselineSnapshotIfMissing {
    param([switch]$Force)
    try {
        if (-not $Force -and (Test-Path -LiteralPath $script:OriginalBaselineFile)) {
            return $true
        }
        $disp = [ModeSwitchNativePS]::GetCurrentDisplayMode()
        $gm = Read-SafeRegDword -Path 'HKCU:\Software\Microsoft\GameBar' -Name 'AllowAutoGameMode'
        $gdvr = Read-SafeRegDword -Path 'HKCU:\System\GameConfigStore' -Name 'GameDVR_Enabled'
        $appCap = Read-SafeRegDword -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\GameDVR' -Name 'AppCaptureEnabled'
        $notif = Read-SafeRegDword -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings' -Name 'NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND'

        $autostartExisted = $false
        $autostartVal = ''
        try {
            $run = Get-ItemProperty -LiteralPath 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'ModeSwitch' -ErrorAction Stop
            if ($null -ne $run.ModeSwitch) {
                $autostartExisted = $true
                $autostartVal = [string]$run.ModeSwitch
            }
        } catch { }

        $snap = [PSCustomObject]@{
            recordedAt             = (Get-Date).ToString('o')
            activeSchemeGuid       = [ModeSwitchNativePS]::GetActiveSchemeGuid()
            activeOverlayGuid      = [ModeSwitchNativePS]::GetActiveOverlayGuid()
            displayWidth           = $disp[0]
            displayHeight          = $disp[1]
            displayRefreshRateHz   = $disp[2]
            gameModeExisted        = $gm.Existed
            allowAutoGameMode      = $gm.Value
            gameDvrExisted         = $gdvr.Existed
            gameDvrEnabled         = $gdvr.Value
            appCaptureExisted      = $appCap.Existed
            appCaptureEnabled      = $appCap.Value
            notificationSoundExisted = $notif.Existed
            notificationSoundValue = $notif.Value
            autostartExisted       = $autostartExisted
            autostartValue         = $autostartVal
        }
        Save-JsonAtomic -Path $script:OriginalBaselineFile -Data $snap
        Write-EngineLog "Captured original baseline snapshot to $script:OriginalBaselineFile"
        return $true
    } catch {
        Write-EngineLog "Baseline capture warning: $($_.Exception.Message)"
        return $false
    }
}

function Get-CurrentProfile {
    try {
        if (-not (Test-Path -LiteralPath $script:ConfigFile)) { return 'Everyday' }
        $cfg = Get-Content -LiteralPath $script:ConfigFile -Raw | ConvertFrom-Json -ErrorAction Stop
        if ($cfg.activeProfile -in @('Everyday','Gaming','Development','Custom')) { return [string]$cfg.activeProfile }
    } catch { }
    return 'Everyday'
}

function Add-ProfileHistory {
    param([string]$FromProfile, [string]$ToProfile)
    try {
        $existing = $null
        if (Test-Path -LiteralPath $script:HistoryFile) {
            $existing = Get-Content -LiteralPath $script:HistoryFile -Raw | ConvertFrom-Json -ErrorAction Stop
        }
        $entries = @()
        if ($existing -and $existing.history) { $entries = @($existing.history) }
        $entries += [PSCustomObject]@{
            Timestamp   = (Get-Date).ToString('o')
            FromProfile = $FromProfile
            ToProfile   = $ToProfile
        }
        if ($entries.Count -gt 250) {
            $entries = @($entries | Select-Object -Last 250)
        }

        $out = [ordered]@{}
        if ($existing -and $existing.PSObject.Properties['baseline']) {
            $out.baseline = $existing.baseline
        }
        $out.history = $entries
        if ($existing -and $existing.PSObject.Properties['closedApps']) {
            $out.closedApps = @($existing.closedApps)
        } else {
            $out.closedApps = @()
        }

        Save-JsonAtomic -Path $script:HistoryFile -Data ([PSCustomObject]$out)
    } catch {
        Write-EngineLog "History write warning: $($_.Exception.Message)"
    }
}

function Resolve-ProfileSourceConfig {
    param(
        $Config,
        [string]$ProfileName,
        [string]$PowerSource
    )
    $srcKey = if ($PowerSource -eq 'AC') { 'ac' } else { 'dc' }
    $prof = $null
    if ($Config -and $Config.profiles -and $Config.profiles.PSObject.Properties[$ProfileName]) {
        $prof = $Config.profiles.PSObject.Properties[$ProfileName].Value
    }

    $powerMode = 'Balanced'
    $refreshHz = 0
    $gameMode = 1
    $gameDvr = if ($ProfileName -eq 'Gaming') { 0 } else { 1 }
    $notifications = if ($ProfileName -eq 'Gaming') { 'FocusAssist' } else { 'Normal' }
    $sleepMinutes = $null

    if ($prof) {
        if ($prof.PSObject.Properties[$srcKey] -and $prof.$srcKey) {
            $sub = $prof.$srcKey
            if ($sub.PSObject.Properties['powerMode'] -and $sub.powerMode) { $powerMode = [string]$sub.powerMode }
            if ($sub.PSObject.Properties['refreshRateHz']) { $refreshHz = [int]$sub.refreshRateHz }
            if ($sub.PSObject.Properties['gameMode']) { $gameMode = [int]$sub.gameMode }
            if ($sub.PSObject.Properties['gameDVR']) { $gameDvr = [int]$sub.gameDVR }
            if ($sub.PSObject.Properties['notifications'] -and $sub.notifications) { $notifications = [string]$sub.notifications }
            if ($sub.PSObject.Properties['sleepAfterMinutes'] -and $null -ne $sub.sleepAfterMinutes) { $sleepMinutes = [int]$sub.sleepAfterMinutes }
        } else {
            if ($prof.PSObject.Properties['powerOverlay'] -and $prof.powerOverlay) { $powerMode = [string]$prof.powerOverlay }
            if ($prof.PSObject.Properties['gameMode']) { $gameMode = [int]$prof.gameMode }
            if ($prof.PSObject.Properties['gameDVR']) { $gameDvr = [int]$prof.gameDVR }
            if ($prof.PSObject.Properties['notifications'] -and $prof.notifications) { $notifications = [string]$prof.notifications }
        }
    }

    if ((Resolve-ModeSwitchPowerPreferenceName $powerMode) -eq 'Custom' -and $Config -and $Config.customPowerPreference) {
        $cp = $Config.customPowerPreference
        $powerMode = if ($PowerSource -eq 'AC') { [string]$cp.acPowerMode } else { [string]$cp.dcPowerMode }
        if ($refreshHz -le 0) {
            $refreshHz = if ($PowerSource -eq 'AC') { [int]$cp.acRefreshRateHz } else { [int]$cp.dcRefreshRateHz }
        }
    }

    return [PSCustomObject]@{
        PowerSource   = $PowerSource
        PowerMode     = (Resolve-ModeSwitchPowerPreferenceName $powerMode)
        RefreshRateHz = $refreshHz
        GameMode      = $gameMode
        GameDVR       = $gameDvr
        Notifications = $notifications,
        SleepMinutes  = $sleepMinutes
    }
}

function Save-SleepBaselineForScheme {
    # Record the original setting for each Windows power scheme before ModeSwitch edits it.
    # Existing snapshot fields are preserved; a scheme is recorded only once.
    $scheme = [ModeSwitchNativePS]::GetActiveSchemeGuid()
    if ([string]::IsNullOrWhiteSpace($scheme) -or -not (Test-Path -LiteralPath $script:OriginalBaselineFile)) {
        throw 'Cannot capture the active power scheme sleep baseline.'
    }
    $snapshot = Get-Content -LiteralPath $script:OriginalBaselineFile -Raw | ConvertFrom-Json -ErrorAction Stop
    if (-not $snapshot.PSObject.Properties['sleepBaselines'] -or $null -eq $snapshot.sleepBaselines) {
        Add-Member -InputObject $snapshot -MemberType NoteProperty -Name 'sleepBaselines' -Value ([PSCustomObject]@{}) -Force
    }
    if ($snapshot.sleepBaselines.PSObject.Properties[$scheme]) { return }
    $timeouts = [ModeSwitchNativePS]::GetSleepTimeoutSeconds($scheme)
    if ($timeouts.Count -ne 2 -or $timeouts[0] -lt 0 -or $timeouts[1] -lt 0) {
        throw "Could not capture sleep timeouts for power scheme $scheme; refusing to overwrite."
    }
    $original = [PSCustomObject]@{ acSeconds = [long]$timeouts[0]; dcSeconds = [long]$timeouts[1] }
    Add-Member -InputObject $snapshot.sleepBaselines -MemberType NoteProperty -Name $scheme -Value $original -Force
    Save-JsonAtomic -Path $script:OriginalBaselineFile -Data $snapshot
    Write-EngineLog "Captured original sleep settings for $scheme (AC=$($original.acSeconds)s; DC=$($original.dcSeconds)s)."
}

function Apply-Profile {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory=$true)]
        [ValidateSet('Everyday','Gaming','Development','Custom')]
        [string]$ProfileName,
        [ValidateSet('Auto','AC','DC')]
        [string]$PowerSource = 'Auto',
        [switch]$CloseOptionalApps,
        [switch]$ApplyDisplayRefresh,
        [switch]$Quiet
    )

    if (-not (Capture-BaselineSnapshotIfMissing)) {
        Write-EngineLog 'FAILED: cannot capture original baseline; refusing potentially irreversible profile changes.'
        return $false
    }

    $current = Get-CurrentProfile
    $resolvedSource = if ($PowerSource -eq 'Auto') { [ModeSwitchNativePS]::GetPowerSource() } else { $PowerSource }
    $profileScript = Join-Path (Join-Path $script:ModeSwitchRoot 'profiles') ($ProfileName.ToLowerInvariant() + '.ps1')
    if (-not (Test-Path -LiteralPath $profileScript)) {
        Write-EngineLog "FAILED: profile script missing: $profileScript"
        return $false
    }

    if (-not (Test-Path -LiteralPath $script:ConfigFile)) {
        Write-EngineLog 'FAILED: config.json is missing; refusing to switch profile.'
        return $false
    }

    $cfg = Get-Content -LiteralPath $script:ConfigFile -Raw | ConvertFrom-Json -ErrorAction Stop
    $resolved = Resolve-ProfileSourceConfig -Config $cfg -ProfileName $ProfileName -PowerSource $resolvedSource

    Write-EngineLog "Applying $ProfileName (current: $current, source: $resolvedSource, powerMode: $($resolved.PowerMode))"
    try {
        $params = @{
            Quiet             = [bool]$Quiet
            ResolvedPowerMode = $resolved.PowerMode
            Notifications     = $resolved.Notifications
            GameMode          = $resolved.GameMode
            GameDVR           = $resolved.GameDVR
        }
        if ($ProfileName -eq 'Gaming') {
            $params.CloseOptionalApps = [bool]$CloseOptionalApps
            if ($cfg.gamingCloseApprovedApps) {
                $params.ApprovedApps = @($cfg.gamingCloseApprovedApps)
            }
        }

        $output = @(& $profileScript @params 2>&1)
        if ($output | Where-Object { $_ -is [System.Management.Automation.ErrorRecord] }) {
            throw (($output | Where-Object { $_ -is [System.Management.Automation.ErrorRecord] } | Out-String).Trim())
        }
        $falseResult = @($output | Where-Object { $_ -eq $false })
        if ($falseResult.Count -gt 0 -or ($output.Count -gt 0 -and $output[-1] -ne $true)) {
            throw 'Profile script did not return an explicit success value.'
        }

        if ($ApplyDisplayRefresh -and $resolved.RefreshRateHz -gt 0) {
            $supported = @([ModeSwitchNativePS]::GetSupportedRefreshRates())
            if ($supported -contains $resolved.RefreshRateHz) {
                $dispRc = [ModeSwitchNativePS]::SetDisplayRefreshRate($resolved.RefreshRateHz)
                Write-EngineLog "Display refresh ($($resolved.RefreshRateHz) Hz) result code: $dispRc"
            } else {
                Write-EngineLog "Skipped unsupported display refresh $($resolved.RefreshRateHz) Hz (supported: $($supported -join ', '))."
            }
        }

        # Apply sleep only after the profile script succeeds. Null = leave Windows untouched.
        if ($null -ne $resolved.SleepMinutes) {
            $sleepMinutes = [int]$resolved.SleepMinutes
            if ($sleepMinutes -lt 0 -or $sleepMinutes -gt 1440) { throw 'Invalid sleep timeout in profile settings.' }
            Save-SleepBaselineForScheme
            $activeSleepScheme = [ModeSwitchNativePS]::GetActiveSchemeGuid()
            $currentSleepTimeouts = [ModeSwitchNativePS]::GetSleepTimeoutSeconds($activeSleepScheme)
            $currentSeconds = if ($resolvedSource -eq 'AC') { [long]$currentSleepTimeouts[0] } else { [long]$currentSleepTimeouts[1] }
            if ($currentSeconds -ne ([long]$sleepMinutes * 60)) {
                & powercfg.exe /change $(if ($resolvedSource -eq 'AC') { 'standby-timeout-ac' } else { 'standby-timeout-dc' }) $sleepMinutes | Out-Null
                if ($LASTEXITCODE -ne 0) { throw "powercfg sleep timeout update failed (exit $LASTEXITCODE)." }
            }
            Write-EngineLog "Applied $resolvedSource idle sleep policy: $sleepMinutes minute(s), zero = never."
        }

        $cfg.previousProfile = $current
        $cfg.activeProfile = $ProfileName
        Save-JsonAtomic -Path $script:ConfigFile -Data $cfg

        Add-ProfileHistory -FromProfile $current -ToProfile $ProfileName
        Write-EngineLog "SUCCESS: $ProfileName applied ($resolvedSource / $($resolved.PowerMode)) and config updated."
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
        if ($target -in @('Everyday','Gaming','Development','Custom') -and $target -ne $cfg.activeProfile) {
            return Apply-Profile -ProfileName $target -Quiet
        }
    } catch { Write-EngineLog "Restore previous profile failed: $($_.Exception.Message)" }
    return $false
}

function Restore-BaselineSettings {
    if (-not (Test-Path -LiteralPath $script:OriginalBaselineFile)) {
        Write-EngineLog 'Baseline restore cancelled: no captured baseline found in backups/original_baseline.json.'
        return $false
    }
    try {
        $snap = Get-Content -LiteralPath $script:OriginalBaselineFile -Raw | ConvertFrom-Json -ErrorAction Stop
        # Restore all sleep policies ModeSwitch touched, on their original power schemes.
        if ($snap.PSObject.Properties['sleepBaselines'] -and $null -ne $snap.sleepBaselines) {
            foreach ($schemeEntry in $snap.sleepBaselines.PSObject.Properties) {
                $scheme = [string]$schemeEntry.Name
                $sleep = $schemeEntry.Value
                $parsedGuid = [Guid]::Empty
                if (-not [Guid]::TryParse($scheme, [ref]$parsedGuid)) { continue }
                if ($null -ne $sleep.acSeconds -and $sleep.acSeconds -ge 0) {
                    & powercfg.exe /setacvalueindex $scheme SUB_SLEEP STANDBYIDLE ([long]$sleep.acSeconds) | Out-Null
                    if ($LASTEXITCODE -ne 0) { throw "Failed restoring original AC sleep setting for $scheme" }
                }
                if ($null -ne $sleep.dcSeconds -and $sleep.dcSeconds -ge 0) {
                    & powercfg.exe /setdcvalueindex $scheme SUB_SLEEP STANDBYIDLE ([long]$sleep.dcSeconds) | Out-Null
                    if ($LASTEXITCODE -ne 0) { throw "Failed restoring original DC sleep setting for $scheme" }
                }
            }
        }
        if (-not [string]::IsNullOrWhiteSpace($snap.activeSchemeGuid)) {
            & powercfg.exe /setactive $snap.activeSchemeGuid | Out-Null
        }
        if (-not [string]::IsNullOrWhiteSpace($snap.activeOverlayGuid)) {
            [void][ModeSwitchNativePS]::SetActiveOverlayGuid([Guid]::Parse($snap.activeOverlayGuid))
        }

        $regSpecs = @(
            @{ Path = 'HKCU:\Software\Microsoft\GameBar'; Name = 'AllowAutoGameMode'; Existed = [bool]$snap.gameModeExisted; Value = [int]$snap.allowAutoGameMode },
            @{ Path = 'HKCU:\System\GameConfigStore'; Name = 'GameDVR_Enabled'; Existed = [bool]$snap.gameDvrExisted; Value = [int]$snap.gameDvrEnabled },
            @{ Path = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\GameDVR'; Name = 'AppCaptureEnabled'; Existed = [bool]$snap.appCaptureExisted; Value = [int]$snap.appCaptureEnabled },
            @{ Path = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings'; Name = 'NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND'; Existed = [bool]$snap.notificationSoundExisted; Value = [int]$snap.notificationSoundValue }
        )
        foreach ($r in $regSpecs) {
            if ($r.Existed) {
                if (-not (Test-Path -LiteralPath $r.Path)) { New-Item -Path $r.Path -Force | Out-Null }
                Set-ItemProperty -LiteralPath $r.Path -Name $r.Name -Value $r.Value -Type DWord
            } elseif (Test-Path -LiteralPath $r.Path) {
                Remove-ItemProperty -LiteralPath $r.Path -Name $r.Name -ErrorAction SilentlyContinue
            }
        }
        Write-EngineLog 'SUCCESS: Restored captured baseline Windows settings.'
        return $true
    } catch {
        Write-EngineLog "FAILED: Baseline restore error: $($_.Exception.Message)"
        return $false
    }
}

function Reset-ToDefaults {
    return Restore-BaselineSettings
}

function Start-OllamaWorkload {
    $command = Get-Command 'ollama.exe' -ErrorAction SilentlyContinue
    if (-not $command) {
        $candidate = Join-Path $env:LOCALAPPDATA 'Programs\Ollama\ollama.exe'
        if (Test-Path -LiteralPath $candidate) { $exe = $candidate } else { return $false }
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
    $processes = Get-Process -Name 'ollama','ollama app' -ErrorAction SilentlyContinue
    if (-not $processes) { return $true }
    foreach ($process in $processes) {
        try { if ($process.MainWindowHandle -ne 0) { [void]$process.CloseMainWindow() } } catch { }
    }
    Write-EngineLog 'Sent graceful close request to Ollama; active background services are not force-killed.'
    return $true
}

function Start-DockerWorkload {
    $candidates = @(
        (Join-Path $env:ProgramFiles 'Docker\Docker\Docker Desktop.exe'),
        (Join-Path $env:LOCALAPPDATA 'Programs\DockerDesktop\Docker Desktop.exe')
    )
    $exe = $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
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
