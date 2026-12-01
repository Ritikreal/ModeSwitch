# Legacy WPF PowerShell launcher (ModeSwitch.exe is the primary async WinForms app).
# Preserved safely with non-destructive defaults.
$ErrorActionPreference = 'Stop'

# 1. Single Instance Mutex Protection
$mutexName = "Global\ModeSwitch_AtlasOS_ProfileManager_SingleInstanceMutex"
$createdNew = $false
$mutex = New-Object System.Threading.Mutex($true, $mutexName, [ref]$createdNew)

if (-not $createdNew) {
    Add-Type -AssemblyName System.Windows.Forms
    [System.Windows.Forms.MessageBox]::Show(
        "ModeSwitch is already running in your system tray.",
        "ModeSwitch",
        [System.Windows.Forms.MessageBoxButtons]::OK,
        [System.Windows.Forms.MessageBoxIcon]::Information
    ) | Out-Null
    exit
}

# 2. Load .NET Assemblies
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

$scriptDir = $PSScriptRoot
$coreDir = Join-Path $scriptDir "core"
$assetsDir = Join-Path $scriptDir "assets"
$uiDir = Join-Path $scriptDir "ui"
$configFile = Join-Path $scriptDir "config.json"

. (Join-Path $coreDir "SystemStatus.ps1")
. (Join-Path $coreDir "ProfileEngine.ps1")

# Load XAML Window
$xamlPath = Join-Path $uiDir "MainWindow.xaml"
[xml]$xaml = Get-Content $xamlPath
$reader = New-Object System.Xml.XmlNodeReader $xaml
$window = [System.Windows.Markup.XamlReader]::Load($reader)

# Map UI Controls
$btnSettings     = $window.FindName("BtnSettings")
$btnMinimize     = $window.FindName("BtnMinimize")
$btnClose        = $window.FindName("BtnClose")
$titleBar        = $window.FindName("TitleBar")

$cardEveryday    = $window.FindName("CardEveryday")
$cardGaming      = $window.FindName("CardGaming")
$cardDev         = $window.FindName("CardDev")

$badgeEveryday   = $window.FindName("BadgeEveryday")
$badgeGaming     = $window.FindName("BadgeGaming")
$badgeDev        = $window.FindName("BadgeDev")

$dockerDot       = $window.FindName("DockerDot")
$txtDockerStatus = $window.FindName("TxtDockerStatus")
$btnToggleDocker = $window.FindName("BtnToggleDocker")

$ollamaDot       = $window.FindName("OllamaDot")
$txtOllamaStatus = $window.FindName("TxtOllamaStatus")
$btnToggleOllama = $window.FindName("BtnToggleOllama")

$comDot          = $window.FindName("ComDot")
$txtComStatus    = $window.FindName("TxtComStatus")

# Brushes
$brushActiveBorder = New-Object System.Windows.Media.SolidColorBrush([System.Windows.Media.Color]::FromRgb(5, 150, 105)) # #059669
$brushActiveBg     = New-Object System.Windows.Media.SolidColorBrush([System.Windows.Media.Color]::FromRgb(21, 33, 27))   # #15211B
$brushDefaultBorder= New-Object System.Windows.Media.SolidColorBrush([System.Windows.Media.Color]::FromRgb(39, 39, 42))   # #27272A
$brushDefaultBg    = New-Object System.Windows.Media.SolidColorBrush([System.Windows.Media.Color]::FromRgb(24, 24, 27))   # #18181B

$brushDotActive    = New-Object System.Windows.Media.SolidColorBrush([System.Windows.Media.Color]::FromRgb(16, 185, 129)) # #10B981
$brushDotInactive  = New-Object System.Windows.Media.SolidColorBrush([System.Windows.Media.Color]::FromRgb(82, 82, 91))   # #52525B

# System Tray Setup
$notifyIcon = New-Object System.Windows.Forms.NotifyIcon
$icons = @{
    "Everyday"    = New-Object System.Drawing.Icon (Join-Path $assetsDir "everyday.ico")
    "Gaming"      = New-Object System.Drawing.Icon (Join-Path $assetsDir "gaming.ico")
    "Development" = New-Object System.Drawing.Icon (Join-Path $assetsDir "development.ico")
}
$customIconPath = Join-Path $assetsDir "custom.ico"
if (Test-Path $customIconPath) { $icons["Custom"] = New-Object System.Drawing.Icon $customIconPath }

$currentProfile = Get-CurrentProfile
$notifyIcon.Icon = if ($icons.ContainsKey($currentProfile)) { $icons[$currentProfile] } else { $icons["Everyday"] }
$notifyIcon.Text = "ModeSwitch - $currentProfile"
$notifyIcon.Visible = $true

# Context Menu for Tray
$contextMenu = New-Object System.Windows.Forms.ContextMenuStrip
$mOpen = New-Object System.Windows.Forms.ToolStripMenuItem("Open ModeSwitch")
$mEveryday = New-Object System.Windows.Forms.ToolStripMenuItem("Everyday Mode")
$mGaming = New-Object System.Windows.Forms.ToolStripMenuItem("Gaming Mode")
$mDev = New-Object System.Windows.Forms.ToolStripMenuItem("Development Mode")
$mReset = New-Object System.Windows.Forms.ToolStripMenuItem("Restore Baseline")
$mExit = New-Object System.Windows.Forms.ToolStripMenuItem("Exit")

$contextMenu.Items.Add($mOpen) | Out-Null
$contextMenu.Items.Add((New-Object System.Windows.Forms.ToolStripSeparator)) | Out-Null
$contextMenu.Items.Add($mEveryday) | Out-Null
$contextMenu.Items.Add($mGaming) | Out-Null
$contextMenu.Items.Add($mDev) | Out-Null
$contextMenu.Items.Add((New-Object System.Windows.Forms.ToolStripSeparator)) | Out-Null
$contextMenu.Items.Add($mReset) | Out-Null
$contextMenu.Items.Add($mExit) | Out-Null
$notifyIcon.ContextMenuStrip = $contextMenu

# UI Update Routine
function Update-UIState {
    $cur = Get-CurrentProfile

    # Update Cards
    $cardEveryday.BorderBrush = if ($cur -eq "Everyday") { $brushActiveBorder } else { $brushDefaultBorder }
    $cardEveryday.Background  = if ($cur -eq "Everyday") { $brushActiveBg } else { $brushDefaultBg }
    $badgeEveryday.Visibility = if ($cur -eq "Everyday") { [System.Windows.Visibility]::Visible } else { [System.Windows.Visibility]::Collapsed }

    $cardGaming.BorderBrush   = if ($cur -eq "Gaming") { $brushActiveBorder } else { $brushDefaultBorder }
    $cardGaming.Background    = if ($cur -eq "Gaming") { $brushActiveBg } else { $brushDefaultBg }
    $badgeGaming.Visibility   = if ($cur -eq "Gaming") { [System.Windows.Visibility]::Visible } else { [System.Windows.Visibility]::Collapsed }

    $cardDev.BorderBrush      = if ($cur -eq "Development") { $brushActiveBorder } else { $brushDefaultBorder }
    $cardDev.Background       = if ($cur -eq "Development") { $brushActiveBg } else { $brushDefaultBg }
    $badgeDev.Visibility      = if ($cur -eq "Development") { [System.Windows.Visibility]::Visible } else { [System.Windows.Visibility]::Collapsed }

    # Update Tray Icon
    $notifyIcon.Icon = if ($icons.ContainsKey($cur)) { $icons[$cur] } else { $icons["Everyday"] }
    $notifyIcon.Text = "ModeSwitch - $cur"
    $mEveryday.Checked = ($cur -eq "Everyday")
    $mGaming.Checked = ($cur -eq "Gaming")
    $mDev.Checked = ($cur -eq "Development")

    # Update Status Indicators
    $status = Get-ModeSwitchSystemStatus
    if ($status.DockerRunning) {
        $dockerDot.Background = $brushDotActive
        $txtDockerStatus.Text = "Active"
        $txtDockerStatus.Foreground = New-Object System.Windows.Media.SolidColorBrush([System.Windows.Media.Color]::FromRgb(212, 212, 216))
    } else {
        $dockerDot.Background = $brushDotInactive
        $txtDockerStatus.Text = "Off"
        $txtDockerStatus.Foreground = New-Object System.Windows.Media.SolidColorBrush([System.Windows.Media.Color]::FromRgb(161, 161, 170))
    }

    if ($status.OllamaRunning) {
        $ollamaDot.Background = $brushDotActive
        $txtOllamaStatus.Text = "Active"
        $txtOllamaStatus.Foreground = New-Object System.Windows.Media.SolidColorBrush([System.Windows.Media.Color]::FromRgb(212, 212, 216))
    } else {
        $ollamaDot.Background = $brushDotInactive
        $txtOllamaStatus.Text = "Off"
        $txtOllamaStatus.Foreground = New-Object System.Windows.Media.SolidColorBrush([System.Windows.Media.Color]::FromRgb(161, 161, 170))
    }

    if ($status.COM3Available) {
        $comDot.Background = $brushDotActive
        $txtComStatus.Text = "Ready"
    } else {
        $comDot.Background = $brushDotInactive
        $txtComStatus.Text = "Standby"
    }
}

# Drag Window
$titleBar.Add_MouseLeftButtonDown({
    $window.DragMove()
})

# Minimize & Close Window handlers
$btnMinimize.Add_Click({
    $window.WindowState = [System.Windows.WindowState]::Minimized
})

$btnClose.Add_Click({
    $window.Hide()
    $notifyIcon.ShowBalloonTip(1500, "ModeSwitch", "Minimized to system tray. Click icon to restore.", [System.Windows.Forms.ToolTipIcon]::None)
})

# Tray Clicks
$notifyIcon.Add_DoubleClick({
    $window.Show()
    $window.WindowState = [System.Windows.WindowState]::Normal
    $window.Activate()
})
$mOpen.Add_Click({
    $window.Show()
    $window.WindowState = [System.Windows.WindowState]::Normal
    $window.Activate()
})
$mExit.Add_Click({
    $notifyIcon.Visible = $false
    $notifyIcon.Dispose()
    $mutex.ReleaseMutex()
    $mutex.Dispose()
    $window.Close()
})

# Profile Switching Actions
$cardEveryday.Add_Click({
    Apply-Profile -ProfileName "Everyday" -Quiet
    Update-UIState
})

$cardGaming.Add_Click({
    Apply-Profile -ProfileName "Gaming" -Quiet
    Update-UIState
})

$cardDev.Add_Click({
    Apply-Profile -ProfileName "Development" -Quiet
    Update-UIState
})

$mEveryday.Add_Click({
    Apply-Profile -ProfileName "Everyday" -Quiet
    Update-UIState
})

$mGaming.Add_Click({
    Apply-Profile -ProfileName "Gaming" -Quiet
    Update-UIState
})

$mDev.Add_Click({
    Apply-Profile -ProfileName "Development" -Quiet
    Update-UIState
})

$mReset.Add_Click({
    Restore-BaselineSettings
    Update-UIState
})

# Dev Tool Controls (Independent Toggles)
$btnToggleDocker.Add_Click({
    $status = Get-ModeSwitchSystemStatus
    if ($status.DockerRunning) {
        Stop-DockerWorkload
    } else {
        Start-DockerWorkload
    }
    Start-Sleep -Milliseconds 600
    Update-UIState
})

$btnToggleOllama.Add_Click({
    $status = Get-ModeSwitchSystemStatus
    if ($status.OllamaRunning) {
        Stop-OllamaWorkload
    } else {
        Start-OllamaWorkload
    }
    Start-Sleep -Milliseconds 600
    Update-UIState
})

# Settings Dialog
$btnSettings.Add_Click({
    $cur = Get-CurrentProfile
    $msg = "ModeSwitch Configuration`n`nActive Profile: $cur`nUse ModeSwitch.exe for full async dashboard, AC/DC profiles, refresh rate, and automation settings.`n`nClick 'Yes' to restore captured baseline Windows settings, or 'No' to close."
    $res = [System.Windows.Forms.MessageBox]::Show($msg, "ModeSwitch Settings", [System.Windows.Forms.MessageBoxButtons]::YesNo, [System.Windows.Forms.MessageBoxIcon]::Question)
    if ($res -eq [System.Windows.Forms.DialogResult]::Yes) {
        Restore-BaselineSettings
        Update-UIState
    }
})

# Initial UI Update
Update-UIState

# Show Window
$window.Show()

# WPF Dispatcher Loop
$app = New-Object System.Windows.Application
$app.Run($window) | Out-Null
