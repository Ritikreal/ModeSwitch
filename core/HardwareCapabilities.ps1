# ModeSwitch Hardware Capability & Win32 Power/Display Helpers
# Safe, non-destructive capability detection with zero fabrication.

if (-not ([System.Management.Automation.PSTypeName]'ModeSwitchNativePS').Type) {
    Add-Type -ReferencedAssemblies 'System.Windows.Forms' -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

public static class ModeSwitchNativePS {
    public static readonly Guid SchemeBalanced = new Guid("381b4222-f694-41f0-9685-ff5bb260df2e");
    public static readonly Guid SchemeHighPerf = new Guid("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
    public static readonly Guid SchemePowerSaver = new Guid("a1841308-3541-4fab-bc81-f71556f20b4a");

    public static readonly Guid OverlayEfficiency = new Guid("961cc777-2547-4f9d-8174-7d86181b8a7a");
    public static readonly Guid OverlayBalanced = Guid.Empty;
    public static readonly Guid OverlayPerformance = new Guid("ded574b5-45a0-4f42-8737-46345c09c238");

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr hMem);

    [StructLayout(LayoutKind.Sequential)]
    public struct MEMORYSTATUSEX {
        public uint dwLength, dwMemoryLoad;
        public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    [DllImport("powrprof.dll")]
    private static extern uint PowerGetActiveScheme(IntPtr UserRootPowerKey, out IntPtr ActivePolicyGuid);

    [DllImport("powrprof.dll")]
    private static extern uint PowerSetActiveScheme(IntPtr UserRootPowerKey, ref Guid SchemeGuid);
    private static readonly Guid SleepSubGroup = new Guid("238c9fa8-0aad-41ed-83f4-97be242c8f20");
    private static readonly Guid SleepIdleSetting = new Guid("29f6c1db-86da-48c5-9fdb-f2b67b1f44da");

    [DllImport("powrprof.dll")]
    private static extern uint PowerReadACValueIndex(IntPtr root, ref Guid scheme, ref Guid group,
        ref Guid setting, out uint value);
    [DllImport("powrprof.dll")]
    private static extern uint PowerReadDCValueIndex(IntPtr root, ref Guid scheme, ref Guid group,
        ref Guid setting, out uint value);

    public static long[] GetSleepTimeoutSeconds(string schemeText) {
        Guid scheme;
        if (!Guid.TryParse(schemeText, out scheme)) return new long[] { -1, -1 };
        Guid group = SleepSubGroup, setting = SleepIdleSetting;
        uint ac, dc;
        try {
            uint resultAc = PowerReadACValueIndex(IntPtr.Zero, ref scheme, ref group, ref setting, out ac);
            uint resultDc = PowerReadDCValueIndex(IntPtr.Zero, ref scheme, ref group, ref setting, out dc);
            return new long[] { resultAc == 0 ? (long)ac : -1L, resultDc == 0 ? (long)dc : -1L };
        } catch { return new long[] { -1L, -1L }; }
    }


    [DllImport("powrprof.dll")]
    private static extern uint PowerGetActualOverlayScheme(out Guid ActualOverlayGuid);

    [DllImport("powrprof.dll")]
    private static extern uint PowerGetOverlaySchemes(out IntPtr OverlayArray, out uint OverlayCount);

    [DllImport("powrprof.dll")]
    private static extern uint PowerSetActiveOverlayScheme(Guid OverlaySchemeGuid);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DEVMODE {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
        public int dmFields, dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
        public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
        public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplaySettingsEx(string lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode, int dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int ChangeDisplaySettingsEx(string lpszDeviceName, ref DEVMODE lpDevMode, IntPtr hwnd, int dwFlags, IntPtr lParam);

    public static string GetPowerSource() {
        return SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Online ? "AC" : "DC";
    }

    public static int GetBatteryPercent() {
        float pct = SystemInformation.PowerStatus.BatteryLifePercent;
        if (pct < 0f || pct > 1f) return -1;
        return (int)Math.Round(pct * 100f);
    }

    public static long[] GetMemoryMb() {
        MEMORYSTATUSEX mem = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)) };
        if (GlobalMemoryStatusEx(ref mem) && mem.ullTotalPhys > 0) {
            long total = (long)(mem.ullTotalPhys / (1024UL * 1024UL));
            long avail = (long)(mem.ullAvailPhys / (1024UL * 1024UL));
            return new long[] { Math.Max(0, total - avail), total };
        }
        return new long[] { 0, 0 };
    }

    public static string GetActiveSchemeGuid() {
        IntPtr p = IntPtr.Zero;
        try {
            if (PowerGetActiveScheme(IntPtr.Zero, out p) == 0 && p != IntPtr.Zero) {
                return ((Guid)Marshal.PtrToStructure(p, typeof(Guid))).ToString();
            }
        } catch { } finally {
            if (p != IntPtr.Zero) LocalFree(p);
        }
        return "";
    }

    public static uint SetActiveSchemeGuid(Guid schemeGuid) {
        return PowerSetActiveScheme(IntPtr.Zero, ref schemeGuid);
    }

    public static string GetActiveOverlayGuid() {
        Guid g;
        try {
            if (PowerGetActualOverlayScheme(out g) == 0) return g.ToString();
        } catch { }
        return "";
    }

    public static string[] GetOverlaySchemes() {
        List<string> list = new List<string>();
        IntPtr arr = IntPtr.Zero;
        uint count = 0;
        try {
            if (PowerGetOverlaySchemes(out arr, out count) == 0 && arr != IntPtr.Zero) {
                int sz = Marshal.SizeOf(typeof(Guid));
                for (uint i = 0; i < count; i++) {
                    Guid g = (Guid)Marshal.PtrToStructure(IntPtr.Add(arr, (int)(i * sz)), typeof(Guid));
                    list.Add(g.ToString());
                }
            }
        } catch { } finally {
            if (arr != IntPtr.Zero) LocalFree(arr);
        }
        return list.ToArray();
    }

    public static uint SetActiveOverlayGuid(Guid overlay) {
        return PowerSetActiveOverlayScheme(overlay);
    }

    public static int[] GetCurrentDisplayMode() {
        string dev = Screen.PrimaryScreen != null ? Screen.PrimaryScreen.DeviceName : null;
        DEVMODE dm = new DEVMODE { dmSize = (short)Marshal.SizeOf(typeof(DEVMODE)) };
        if (EnumDisplaySettingsEx(dev, -1, ref dm, 0)) {
            return new int[] { dm.dmPelsWidth, dm.dmPelsHeight, dm.dmDisplayFrequency };
        }
        return new int[] { 0, 0, 0 };
    }

    public static int[] GetSupportedRefreshRates() {
        HashSet<int> rates = new HashSet<int>();
        string dev = Screen.PrimaryScreen != null ? Screen.PrimaryScreen.DeviceName : null;
        DEVMODE cur = new DEVMODE { dmSize = (short)Marshal.SizeOf(typeof(DEVMODE)) };
        if (!EnumDisplaySettingsEx(dev, -1, ref cur, 0)) return new int[0];

        DEVMODE mode = new DEVMODE { dmSize = cur.dmSize };
        int i = 0;
        while (EnumDisplaySettingsEx(dev, i++, ref mode, 0)) {
            if (mode.dmPelsWidth == cur.dmPelsWidth && mode.dmPelsHeight == cur.dmPelsHeight &&
                mode.dmBitsPerPel == cur.dmBitsPerPel && mode.dmDisplayFrequency > 1) {
                rates.Add(mode.dmDisplayFrequency);
            }
            mode = new DEVMODE { dmSize = cur.dmSize };
        }
        List<int> sorted = new List<int>(rates);
        sorted.Sort();
        return sorted.ToArray();
    }

    public static int SetDisplayRefreshRate(int hz) {
        if (hz <= 0) return 0;
        string dev = Screen.PrimaryScreen != null ? Screen.PrimaryScreen.DeviceName : null;
        DEVMODE cur = new DEVMODE { dmSize = (short)Marshal.SizeOf(typeof(DEVMODE)) };
        if (!EnumDisplaySettingsEx(dev, -1, ref cur, 0)) return -1;
        if (cur.dmDisplayFrequency == hz) return 0;

        DEVMODE candidate = new DEVMODE { dmSize = cur.dmSize };
        int i = 0;
        bool found = false;
        while (EnumDisplaySettingsEx(dev, i++, ref candidate, 0)) {
            if (candidate.dmPelsWidth == cur.dmPelsWidth && candidate.dmPelsHeight == cur.dmPelsHeight &&
                candidate.dmBitsPerPel == cur.dmBitsPerPel && candidate.dmDisplayOrientation == cur.dmDisplayOrientation &&
                candidate.dmDisplayFrequency == hz) {
                found = true;
                break;
            }
            candidate = new DEVMODE { dmSize = cur.dmSize };
        }
        if (!found) return -2;
        candidate.dmFields = 0x40000 | 0x80000 | 0x100000 | 0x400000;
        int rcTest = ChangeDisplaySettingsEx(dev, ref candidate, IntPtr.Zero, 0x02, IntPtr.Zero);
        if (rcTest != 0) return rcTest;
        return ChangeDisplaySettingsEx(dev, ref candidate, IntPtr.Zero, 0x01, IntPtr.Zero);
    }
}
'@
}

function Resolve-ModeSwitchPowerPreferenceName {
    param([string]$Preference)
    if ([string]::IsNullOrWhiteSpace($Preference)) { return 'Balanced' }
    $clean = ($Preference -replace '\s+', '').ToLowerInvariant()
    switch ($clean) {
        'batterysaver'        { return 'BatterySaver' }
        'bestpowerefficiency' { return 'BatterySaver' }
        'powersaver'          { return 'BatterySaver' }
        'balanced'            { return 'Balanced' }
        'performance'         { return 'Performance' }
        'bestperformance'     { return 'Performance' }
        'highperformance'     { return 'Performance' }
        'custom'              { return 'Custom' }
        default               { return 'Balanced' }
    }
}

function Get-ModeSwitchInstalledDevTools {
    $tools = [System.Collections.Generic.List[string]]::new()
    $checks = @(
        @{ Label = 'Git';      Cmd = 'git.exe';    Path = (Join-Path $env:ProgramFiles 'Git\cmd\git.exe') },
        @{ Label = 'VS Code';  Cmd = 'code.cmd';   Path = (Join-Path $env:LOCALAPPDATA 'Programs\Microsoft VS Code\Code.exe') },
        @{ Label = 'Cursor';   Cmd = 'cursor.cmd'; Path = (Join-Path $env:LOCALAPPDATA 'Programs\cursor\Cursor.exe') },
        @{ Label = 'Python';   Cmd = 'python.exe'; Path = '' },
        @{ Label = 'Node.js';  Cmd = 'node.exe';   Path = (Join-Path $env:ProgramFiles 'nodejs\node.exe') },
        @{ Label = 'WSL';      Cmd = 'wsl.exe';    Path = (Join-Path $env:SystemRoot 'System32\wsl.exe') },
        @{ Label = 'Terminal'; Cmd = 'wt.exe';     Path = (Join-Path $env:LOCALAPPDATA 'Microsoft\WindowsApps\wt.exe') },
        @{ Label = 'Docker';   Cmd = 'docker.exe'; Path = (Join-Path $env:ProgramFiles 'Docker\Docker\Docker Desktop.exe') },
        @{ Label = 'Ollama';   Cmd = 'ollama.exe'; Path = (Join-Path $env:LOCALAPPDATA 'Programs\Ollama\ollama.exe') }
    )
    foreach ($item in $checks) {
        $found = [bool](Get-Command $item.Cmd -ErrorAction SilentlyContinue)
        if (-not $found -and -not [string]::IsNullOrEmpty($item.Path)) {
            $found = Test-Path -LiteralPath $item.Path
        }
        if ($found) { [void]$tools.Add($item.Label) }
    }
    return @($tools)
}

function Get-ModeSwitchCapabilities {
    $overlays = @([ModeSwitchNativePS]::GetOverlaySchemes())
    $disp = [ModeSwitchNativePS]::GetCurrentDisplayMode()
    $rates = @([ModeSwitchNativePS]::GetSupportedRefreshRates())

    $hasAmdSlider = $false
    try {
        $amdOut = (& powercfg.exe /q SCHEME_CURRENT c763b4ec-0e50-4b6b-9bed-2b92a6ee884e 2>$null | Out-String)
        $hasAmdSlider = ($LASTEXITCODE -eq 0 -and $amdOut -match '7ec1751b-60ed-4588-afb5-9819d3d77d90')
    } catch { }

    $schemes = @()
    try {
        $listLines = @(& powercfg.exe /list 2>$null)
        foreach ($line in $listLines) {
            if ($line -match '([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})') {
                $schemes += $matches[1]
            }
        }
    } catch { }

    $ports = @()
    try { $ports = @([System.IO.Ports.SerialPort]::GetPortNames() | Sort-Object) } catch { }

    return [PSCustomObject]@{
        SupportsOverlaySchemes = ($overlays.Count -gt 0)
        SupportedOverlays      = $overlays
        AvailableSchemes       = $schemes
        HasAmdPowerSlider      = $hasAmdSlider
        DisplayWidth           = $disp[0]
        DisplayHeight          = $disp[1]
        CurrentRefreshRateHz   = $disp[2]
        SupportedRefreshRates  = $rates
        IsAtlasOS              = (Test-Path -LiteralPath (Join-Path $env:SystemRoot 'AtlasModules'))
        InstalledDevTools      = (Get-ModeSwitchInstalledDevTools)
        ActiveComPorts         = $ports
    }
}

function Set-ModeSwitchPowerMode {
    param(
        [Parameter(Mandatory = $true)]
        [string]$PowerMode
    )

    $norm = Resolve-ModeSwitchPowerPreferenceName -Preference $PowerMode
    $overlays = @([ModeSwitchNativePS]::GetOverlaySchemes())

    if ($overlays.Count -gt 0) {
        # Ensure Balanced base scheme is active for Windows 11 Modern Standby overlay support.
        $balancedStr = [ModeSwitchNativePS]::SchemeBalanced.ToString()
        if ([ModeSwitchNativePS]::GetActiveSchemeGuid() -ne $balancedStr) {
            & powercfg.exe /setactive $balancedStr | Out-Null
            if ($LASTEXITCODE -ne 0) {
                throw "Failed to activate Windows Balanced base power scheme ($balancedStr)."
            }
        }

        $targetOverlay = switch ($norm) {
            'BatterySaver' { [ModeSwitchNativePS]::OverlayEfficiency }
            'Performance'  { [ModeSwitchNativePS]::OverlayPerformance }
            default        { [ModeSwitchNativePS]::OverlayBalanced }
        }

        if ($targetOverlay -ne [Guid]::Empty -and ($overlays -notcontains $targetOverlay.ToString())) {
            throw "Power mode overlay $norm ($targetOverlay) is not supported on this device."
        }

        $rc = [ModeSwitchNativePS]::SetActiveOverlayGuid($targetOverlay)
        if ($rc -ne 0) {
            throw "PowerSetActiveOverlayScheme($norm) failed with Win32 error $rc."
        }
        $verified = [ModeSwitchNativePS]::GetActiveOverlayGuid()
        if ($verified -ne $targetOverlay.ToString()) {
            throw "Power mode overlay verification mismatch (expected $targetOverlay, got $verified)."
        }
        return $norm
    }

    # Legacy ACPI fallback when no overlay schemes exist.
    $targetPlan = switch ($norm) {
        'BatterySaver' { [ModeSwitchNativePS]::SchemePowerSaver.ToString() }
        'Performance'  { [ModeSwitchNativePS]::SchemeHighPerf.ToString() }
        default        { [ModeSwitchNativePS]::SchemeBalanced.ToString() }
    }
    $schemes = @()
    foreach ($line in @(& powercfg.exe /list 2>$null)) {
        if ($line -match '([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})') {
            $schemes += $matches[1].ToLowerInvariant()
        }
    }
    if ($schemes -notcontains $targetPlan.ToLowerInvariant()) {
        $balanced = [ModeSwitchNativePS]::SchemeBalanced.ToString()
        if ($schemes -contains $balanced.ToLowerInvariant()) {
            $targetPlan = $balanced
        } else {
            $active = [ModeSwitchNativePS]::GetActiveSchemeGuid()
            if ($schemes -contains $active.ToLowerInvariant()) {
                Write-Verbose "Requested plan not installed. Preserving the current valid scheme: $active"
                return 'Balanced'
            }
            throw 'No supported power scheme could be identified; refusing to change power mode.'
        }
    }
    & powercfg.exe /setactive $targetPlan | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "powercfg /setactive $targetPlan failed with exit code $LASTEXITCODE."
    }
    return $norm
}
