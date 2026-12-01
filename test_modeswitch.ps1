# ModeSwitch Portable Verification Suite
# Captures initial config & Windows settings, runs checks, and restores original state.

$ErrorActionPreference = 'Stop'
$rootDir = $PSScriptRoot
. (Join-Path $rootDir 'core\SystemStatus.ps1')
. (Join-Path $rootDir 'core\ProfileEngine.ps1')

$script:results = New-Object System.Collections.Generic.List[object]

function Record-Test {
    param([string]$Name, [bool]$Passed, [string]$Details)
    $script:results.Add([PSCustomObject]@{
        Test    = $Name
        Status  = if ($Passed) { 'PASS' } else { 'FAIL' }
        Details = $Details
    })
    $tag = if ($Passed) { 'PASS' } else { 'FAIL' }
    Write-Host "[$tag] $Name - $Details"
}

Write-Host '=== STARTING MODESWITCH VERIFICATION SUITE ==='

$configPath = Join-Path $rootDir 'config.json'
$historyPath = Join-Path $rootDir 'state_history.json'
$origConfigRaw = if (Test-Path -LiteralPath $configPath) { Get-Content -LiteralPath $configPath -Raw } else { $null }
$origHistoryRaw = if (Test-Path -LiteralPath $historyPath) { Get-Content -LiteralPath $historyPath -Raw } else { $null }
$origOverlay = [ModeSwitchNativePS]::GetActiveOverlayGuid()
$origGameMode = Read-SafeRegDword -Path 'HKCU:\Software\Microsoft\GameBar' -Name 'AllowAutoGameMode'
$origGameDvr = Read-SafeRegDword -Path 'HKCU:\System\GameConfigStore' -Name 'GameDVR_Enabled'
$origAppCap = Read-SafeRegDword -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\GameDVR' -Name 'AppCaptureEnabled'
$origNotif = Read-SafeRegDword -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings' -Name 'NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND'

try {
    # 1. Obsolete Path Audit
    $staleMatches = @(
        Get-ChildItem -LiteralPath $rootDir -Recurse -File |
            Where-Object {
                $_.FullName -notmatch '\\backup\\|\\backups\\|\\logs\\|\\\.git\\' -and
                $_.Extension -in @('.ps1', '.vbs', '.cs', '.json', '.xaml') -and
                $_.Name -ne 'test_modeswitch.ps1'
            } |
            Select-String -Pattern 'Tools\\ModeSwitch|ritik\\\.wslconfig'
    )
    Record-Test 'Obsolete Path Audit' ($staleMatches.Count -eq 0) "Stale matches in active source/scripts: $($staleMatches.Count)"

    # 2. Hardware Capability Detection
    $caps = Get-ModeSwitchCapabilities
    $hasDisp = ($caps.DisplayWidth -gt 0 -and $caps.SupportedRefreshRates.Count -gt 0)
    $hasPower = ($caps.AvailableSchemes.Count -gt 0)
    Record-Test 'Hardware Capability Detection' ($hasDisp -and $hasPower) "Display=$($caps.DisplayWidth)x$($caps.DisplayHeight)@$($caps.CurrentRefreshRateHz)Hz, Rates=$($caps.SupportedRefreshRates -join '/'), Overlays=$($caps.SupportedOverlays.Count), AtlasOS=$($caps.IsAtlasOS)"

    # 3. Independent Power Mode Overlay Transitions
    $pBal = Set-ModeSwitchPowerMode -PowerMode 'Balanced'
    $vBal = [ModeSwitchNativePS]::GetActiveOverlayGuid()
    $pEff = Set-ModeSwitchPowerMode -PowerMode 'BatterySaver'
    $vEff = [ModeSwitchNativePS]::GetActiveOverlayGuid()
    $pPerf = Set-ModeSwitchPowerMode -PowerMode 'Performance'
    $vPerf = [ModeSwitchNativePS]::GetActiveOverlayGuid()
    $overlayOk = ($pBal -eq 'Balanced' -and $vBal -eq [ModeSwitchNativePS]::OverlayBalanced.ToString()) -and
                 ($pEff -eq 'BatterySaver' -and $vEff -eq [ModeSwitchNativePS]::OverlayEfficiency.ToString()) -and
                 ($pPerf -eq 'Performance' -and $vPerf -eq [ModeSwitchNativePS]::OverlayPerformance.ToString())
    Record-Test 'Power Mode Overlay Transitions' $overlayOk "Balanced=$vBal, Efficiency=$vEff, Performance=$vPerf"

    # 4. Gaming Profile Transition
    $tGame = Apply-Profile -ProfileName 'Gaming' -Quiet
    $gdvr = (Get-ItemProperty 'HKCU:\System\GameConfigStore' -Name 'GameDVR_Enabled').GameDVR_Enabled
    $gm = (Get-ItemProperty 'HKCU:\Software\Microsoft\GameBar' -Name 'AllowAutoGameMode').AllowAutoGameMode
    Record-Test 'Switch to Gaming Profile' ($tGame -and (Get-CurrentProfile) -eq 'Gaming' -and $gdvr -eq 0 -and $gm -eq 1) "Active=$(Get-CurrentProfile), GameMode=$gm, GameDVR=$gdvr"

    # 5. Development Profile + Docker/Ollama Safety
    $tDev = Apply-Profile -ProfileName 'Development' -Quiet
    $ollamaRunning = [bool](Get-Process -Name 'ollama','ollama app' -ErrorAction SilentlyContinue)
    $dockerRunning = [bool](Get-Process -Name 'Docker Desktop' -ErrorAction SilentlyContinue)
    Record-Test 'Development Profile & Manual Workloads' ($tDev -and (Get-CurrentProfile) -eq 'Development') "Active=$(Get-CurrentProfile), Tools=$($caps.InstalledDevTools -join ','), Ollama=$ollamaRunning, Docker=$dockerRunning"

    # 6. Custom Profile Transition
    $tCust = Apply-Profile -ProfileName 'Custom' -Quiet
    Record-Test 'Switch to Custom Profile' ($tCust -and (Get-CurrentProfile) -eq 'Custom') "Active=$(Get-CurrentProfile)"

    # 7. Everyday Profile Transition (Default)
    $tEv = Apply-Profile -ProfileName 'Everyday' -Quiet
    $notifVal = (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings' -Name 'NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND').NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND
    Record-Test 'Switch to Everyday Default' ($tEv -and (Get-CurrentProfile) -eq 'Everyday' -and $notifVal -eq 1) "Active=$(Get-CurrentProfile), NotifSound=$notifVal"

    # 8. Restore Previous Profile
    $tPrev = Restore-PreviousProfile
    Record-Test 'Restore Previous Profile' ($tPrev -and (Get-CurrentProfile) -eq 'Custom') "Restored to $(Get-CurrentProfile)"

    # 9. Baseline Integrity in state_history.json & backups
    $histObj = Get-Content -LiteralPath $historyPath -Raw | ConvertFrom-Json
    $hasHistBaseline = ($null -ne $histObj.baseline)
    $hasOrigFile = Test-Path -LiteralPath (Join-Path $rootDir 'backups\original_baseline.json')
    Record-Test 'Baseline Metadata Preserved' ($hasHistBaseline -and $hasOrigFile) "history.baseline=$hasHistBaseline, original_baseline.json=$hasOrigFile"

    # 10. System Status Inspector
    $st = Get-ModeSwitchSystemStatus
    Record-Test 'System Status Inspector' ($st.RAM_Total_MB -gt 0 -and $st.DisplayMode -match '\d+x\d+') "RAM=$($st.RAM_Usage_MB)/$($st.RAM_Total_MB)MB, Power=$($st.PowerSource)/$($st.PowerMode), Display=$($st.DisplayMode)@$($st.RefreshRateHz)Hz"

    # 11. Security & Core Services Untouched
    $amdPmf = Get-SafeServiceStatusText 'amdpmfservice'
    $fw = Get-SafeServiceStatusText 'mpssvc'
    $def = Get-SafeServiceStatusText 'WinDefend'
    $secOk = ($amdPmf -eq 'Running' -and $fw -eq 'Running' -and $def -eq 'Running')
    Record-Test 'Security & AMD PMF Preserved' $secOk "AMD_PMF=$amdPmf, Firewall=$fw, Defender=$def"
}
catch {
    Record-Test 'Suite Execution Exception' $false "$($_.Exception.Message) (line $($_.InvocationInfo.ScriptLineNumber))"
}
finally {
    Write-Host 'Restoring pre-test Windows settings and repository state...'
    if (-not [string]::IsNullOrWhiteSpace($origOverlay)) {
        try { [void][ModeSwitchNativePS]::SetActiveOverlayGuid([Guid]::Parse($origOverlay)) } catch { }
    }
    foreach ($r in @(
        @{ Path = 'HKCU:\Software\Microsoft\GameBar'; Name = 'AllowAutoGameMode'; State = $origGameMode },
        @{ Path = 'HKCU:\System\GameConfigStore'; Name = 'GameDVR_Enabled'; State = $origGameDvr },
        @{ Path = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\GameDVR'; Name = 'AppCaptureEnabled'; State = $origAppCap },
        @{ Path = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings'; Name = 'NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND'; State = $origNotif }
    )) {
        try {
            if ($r.State.Existed) {
                if (-not (Test-Path -LiteralPath $r.Path)) { New-Item -Path $r.Path -Force | Out-Null }
                Set-ItemProperty -LiteralPath $r.Path -Name $r.Name -Value $r.State.Value -Type DWord
            } elseif (Test-Path -LiteralPath $r.Path) {
                Remove-ItemProperty -LiteralPath $r.Path -Name $r.Name -ErrorAction SilentlyContinue
            }
        } catch { }
    }
    if ($null -ne $origConfigRaw) {
        [System.IO.File]::WriteAllText($configPath, $origConfigRaw, [System.Text.UTF8Encoding]::new($false))
    }
    if ($null -ne $origHistoryRaw) {
        [System.IO.File]::WriteAllText($historyPath, $origHistoryRaw, [System.Text.UTF8Encoding]::new($false))
    }
}

Write-Host '=== TEST SUITE COMPLETE ==='
$script:results | Format-Table -AutoSize
$failed = @($script:results | Where-Object { $_.Status -eq 'FAIL' })
if ($failed.Count -gt 0) {
    exit 1
}
exit 0
