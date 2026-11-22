# ModeSwitch Test Suite
$ErrorActionPreference = 'SilentlyContinue'
$rootDir = "C:\Users\ritik\Tools\ModeSwitch"
. (Join-Path $rootDir "core\SystemStatus.ps1")
. (Join-Path $rootDir "core\ProfileEngine.ps1")

$results = @()

function Record-Test($name, $passed, $details) {
    global:results += [PSCustomObject]@{
        Test = $name
        Status = if ($passed) { "PASS" } else { "FAIL" }
        Details = $details
    }
    Write-Host "[$((if ($passed) { 'PASS' } else { 'FAIL' }))] $name - $details"
}

Write-Host "=== STARTING MODESWITCH VERIFICATION TESTS ==="

# Test 1: COM3 Accessibility Check
$comDevice = Get-PnpDevice -Class 'Ports' -ErrorAction SilentlyContinue | Where-Object { $_.FriendlyName -like "*COM3*" }
$t1 = ($comDevice -ne $null)
Record-Test "COM3 Availability" $t1 "Device: $($comDevice.FriendlyName) (Status: $($comDevice.Status))"

# Test 2: Apply Gaming Profile
$t2 = Apply-Profile -ProfileName "Gaming" -Quiet
$active = Get-CurrentProfile
$gdvr = (Get-ItemProperty 'HKCU:\System\GameConfigStore' -Name 'GameDVR_Enabled').GameDVR_Enabled
Record-Test "Switch to Gaming Profile" ($t2 -and $active -eq "Gaming" -and $gdvr -eq 0) "Active: $active, GameDVR: $gdvr (0=Suppressed)"

# Test 3: Apply Development Profile
$t3 = Apply-Profile -ProfileName "Development" -Quiet
$active = Get-CurrentProfile
$wslContent = Get-Content 'C:\Users\ritik\.wslconfig' -Raw
Record-Test "Switch to Development Profile" ($t3 -and $active -eq "Development" -and $wslContent -match "memory=8GB") "Active: $active, WSL2 memory cap: 8GB"

# Test 4: Docker and Ollama Not Automatically Started
$ollamaRunning = [bool](Get-Process -Name "ollama" -ErrorAction SilentlyContinue)
$dockerRunning = [bool](Get-Process -Name "Docker Desktop" -ErrorAction SilentlyContinue)
Record-Test "Docker/Ollama Inactive by Default in Dev" (-not $ollamaRunning -and -not $dockerRunning) "Ollama: $ollamaRunning, Docker Desktop: $dockerRunning"

# Test 5: Apply Everyday Profile
$t5 = Apply-Profile -ProfileName "Everyday" -Quiet
$active = Get-CurrentProfile
Record-Test "Switch to Everyday Profile" ($t5 -and $active -eq "Everyday") "Active: $active"

# Test 6: Restore Previous Profile
$t6 = Restore-PreviousProfile
$active = Get-CurrentProfile
Record-Test "Restore Previous Profile" ($active -eq "Development") "Restored to: $active"

# Test 7: Return to Everyday
$t7 = Apply-Profile -ProfileName "Everyday" -Quiet
$active = Get-CurrentProfile
Record-Test "Return to Everyday" ($active -eq "Everyday") "Active: $active"

# Test 8: GetSystemStatus Output
$sysStatus = Get-ModeSwitchSystemStatus
Record-Test "System Status Inspector" ($sysStatus.RAM_Total_MB -gt 0) "RAM Used: $($sysStatus.RAM_Usage_MB)MB, Total: $($sysStatus.RAM_Total_MB)MB, Profile: $($sysStatus.ActiveProfile)"

# Test 9: Verify Essential Services Untouched
$amdPmf = (Get-Service -Name "amdpmfservice" -ErrorAction SilentlyContinue).Status
$defender = (Get-MpComputerStatus).AntivirusEnabled
Record-Test "Security and AMD Core Preservation" ($amdPmf -eq "Running" -and $defender -eq $true) "AMD PMF: $amdPmf, Defender: $defender"

Write-Host "=== TEST SUITE COMPLETE ==="
$results | Format-Table -AutoSize
