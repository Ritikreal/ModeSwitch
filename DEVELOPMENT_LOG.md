# Development Log

## 2026-12-01 - Comprehensive Development Pass (`dev/comprehensive-pass`)

### Summary of Changes
- **Branch & Path Migration:**
  - Created `dev/comprehensive-pass` from `repair/ui-backend-pass` preserving all uncommitted repair work.
  - Audited and replaced obsolete `C:\Users\ritik\Tools\ModeSwitch` and `C:\Users\ritik\.wslconfig` paths in `ModeSwitch.vbs`, `create_shortcuts.ps1`, `test_modeswitch.ps1`, `assets/generate_icons.ps1`, and `ModeSwitch.ps1`.
  - Updated Desktop shortcuts (`ModeSwitch.lnk` + quick switches) via `create_shortcuts.ps1` to target `%USERPROFILE%\Documents\Projects\ModeSwitch`.
  - Restored lost `baseline` metadata in `state_history.json` and fixed `Add-ProfileHistory` in `core/ProfileEngine.ps1` so `baseline` and `closedApps` are preserved with bounded history (250 entries).
- **Native Win32 System Layer & Power/Display Backend:**
  - Added `src/Models.cs` and `src/NativeSystem.cs` for zero-WMI, zero-PowerShell telemetry (`GetSystemTimes`, `GlobalMemoryStatusEx`, `SystemInformation.PowerStatus`), `powrprof.dll` Windows 11 Power Mode Overlay management (`PowerGetOverlaySchemes`, `PowerGetActualOverlayScheme`, `PowerSetActiveOverlayScheme`), `EnumDisplaySettingsEx` / `ChangeDisplaySettingsEx` refresh-rate switching, dynamic dev-tool discovery, and `SerialPort.GetPortNames()` COM port probing.
  - Added `core/HardwareCapabilities.ps1` and upgraded `core/SystemStatus.ps1`, `core/ProfileEngine.ps1`, `profiles/everyday.ps1`, `profiles/gaming.ps1`, `profiles/development.ps1`, and new `profiles/custom.ps1` with separate AC/DC profile resolution and safe fallback when WMI/SCM is restricted.
- **Async Bridge, Backups & Automation:**
  - Replaced regex `config.json` parsing with `System.Web.Script.Serialization.JavaScriptSerializer` in `src/ConfigStore.cs` with atomic `.tmp` writes, automatic timestamped backups in `backups/` (max 15), backup restoration, `backups/original_baseline.json` capture, and optional `HKCU\...\Run` startup registration (`--minimized`).
  - Rewrote `src/BackendBridge.cs` with `SemaphoreSlim` serialization, `TaskCompletionSource` non-blocking PowerShell invocation (used only on actual profile switches), independent Power Mode & Refresh Rate switching, and safe `RestoreOriginalWindowsSettingsAsync`.
  - Added `src/AutomationService.cs` listening to `SystemEvents.PowerModeChanged` & `SystemEvents.DisplaySettingsChanged` with priority rules (Battery Low -> App Rules -> Charger AC/DC), hysteresis, manual override detection, and automatic previous-profile restoration on app exit.
- **Modern Dark Graphite WinForms UI:**
  - Added `app.manifest` (Per-Monitor V2 DPI, `asInvoker`) and DPI initialization in `src/Program.cs`.
  - Built `src/Theme.cs`, `src/DashboardPanel.cs`, `src/AutomationPanel.cs`, `src/SettingsPanel.cs`, updated `src/ProfileCard.cs`, `src/MainForm.cs` (4 profiles, independent Power Mode & Hz bars, segmented tabs, rich tray submenus), generated `assets/custom.ico`, and removed obsolete `src/SettingsForm.cs`.

### Verification Executed
- **C# Compilation (`csc.exe /warn:4 /target:winexe /win32manifest:app.manifest`):** Exited 0 with 0 warnings across all 12 files in `src/`.
- **Native Unit Checks (`VerifyNative.exe`):** 19 / 19 passed (profile/power normalization, injection rejection, JSON formatting with backslashes, 2880x1800 display + 48/60/75/100/120 Hz + overlay + AtlasOS + dev tools detection, unsupported 360 Hz rejection).
- **WinForms & Backend Integration (`VerifyWinForms.exe`):** 10 / 10 passed (config backup/restore, async Gaming switch, `RestorePreviousProfileAsync`, independent BatterySaver overlay verification, `RestoreOriginalWindowsSettingsAsync`, `MainForm` + `NotifyIcon` + `AutomationService` lifecycle).
- **PowerShell End-to-End Suite (`test_modeswitch.ps1`):** 11 / 11 passed on the host Windows 11 + AtlasOS laptop (`Balanced` / `Efficiency` / `Performance` overlays, `Gaming` / `Development` / `Custom` / `Everyday` profiles, `Restore-PreviousProfile`, `baseline` preservation, `Defender`/`Firewall`/`amdpmfservice` intact, pre-test settings restored).

### Remaining / Unverified Items
- Live `60 Hz <-> 120 Hz` `ChangeDisplaySettingsEx` mode transition needs interactive `WinSta0\Default` desktop verification (the background runner desktop `exebox` returns `DISP_CHANGE_FAILED = -1`, which the app logs honestly without fabricating success).
- Live battery discharge below `<= 20%`, live app launch/exit automation triggers, and Windows logon `--minimized` autostart across a reboot were not simulated.
- Final release executable (`ModeSwitch.exe`) is intentionally not committed in this source-review push; build with the `csc.exe` command in `README.md` after review.

---

## 2026-11-23 - Repair and redesign pass

### Changes made
- Created branch `repair/ui-backend-pass` from `main` to keep the original uploaded version intact.
- Rebuilt the main WinForms window around a responsive table layout with clearer hierarchy, evenly sized profile cards, consistent spacing and a compact status footer.
- Fixed the PowerShell bridge by using UTF-16LE Base64 encoded commands instead of fragile nested quoting.
- Added profile-name validation, a 60-second process timeout and exit-code-based success reporting.
- Reworked the profile engine so it updates `config.json` only after a profile script explicitly returns success.
- Made configuration and log paths relative to the application directory instead of hardcoding a specific Windows username/project folder.
- Removed automatic WSL configuration changes from Everyday and Development in this repair pass.
- Kept Docker and Ollama manual.
- Replaced the misleading "Restore Windows Defaults" action with a safe settings panel.

### Safety invariants
- Do not enable BitLocker or Device Encryption.
- Do not disable Defender, Firewall, Windows Update, AMD PMF/CPPC, essential services, networking, audio or drivers.
- Do not delete WSL distributions, Docker images/containers/volumes, Ollama models or user data.
- Do not force-kill Docker or Ollama processes.
- Do not claim a profile is active unless the backend reports success and the persisted state confirms it.
