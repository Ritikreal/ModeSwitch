# ModeSwitch Master Development Checklist (100 Tasks)

Target System: HP OmniBook X Flip 16 · AMD Ryzen AI 7 350 · Radeon 860M · 32 GB RAM · 2880x1800 @ 120 Hz · Windows 11 (25H2 Build 26200) + AtlasOS  
Repository Root: `%USERPROFILE%\Documents\Projects\ModeSwitch`  
Active Branch: `dev/comprehensive-pass`  
Summary: **96 / 100 implemented and verified**, **4 remaining live-desktop / reboot / discharge checks** (`T038`, `T043`, `T074`, `T099`).

---

## 1. Existing Architecture & Bug Audit (T001–T007)

- [x] **T001** Inspect repository structure, Git branches (`main`, `repair/ui-backend-pass`, `origin/ui-refresh`), stash state, and existing uncommitted modifications.
- [x] **T002** Create dedicated development branch (`dev/comprehensive-pass`) preserving existing uncommitted repair work without altering `main`.
- [x] **T003** Audit and replace all obsolete hardcoded `C:\Users\ritik\Tools\ModeSwitch` and `C:\Users\ritik\.wslconfig` paths across `ModeSwitch.vbs`, `create_shortcuts.ps1`, `test_modeswitch.ps1`, `assets/generate_icons.ps1`, and legacy references.
- [x] **T004** Audit and fix Desktop shortcut targets (`ModeSwitch.lnk` and quick-switch shortcuts) so they resolve against `%USERPROFILE%\Documents\Projects\ModeSwitch` instead of `C:\Users\ritik\Tools\ModeSwitch`.
- [x] **T005** Fix `ProfileEngine.ps1` `Add-ProfileHistory` bug where rewriting `state_history.json` dropped the captured `baseline` metadata object.
- [x] **T006** Replace brittle regex-only profile detection in `BackendBridge.cs` with structured `.NET` `JavaScriptSerializer` JSON parsing (`System.Web.Extensions`) supporting full configuration schema.
- [x] **T007** Audit `ModeSwitch.ps1` and `ui/MainWindow.xaml` legacy assumptions (`Reset-ToDefaults`, synchronous UI blocks, stale WSL message) and align or clearly mark legacy launchers.

## 2. Reliable Windows Power-Plan & Power-Mode Management (T008–T014)

- [x] **T008** Probe supported Windows power schemes (`powercfg /list` + `powrprof.dll` `PowerGetActiveScheme`) at startup instead of assuming Power Saver or High Performance plans exist on Modern Standby (S0) hardware.
- [x] **T009** Detect supported Windows 11 Power Mode Overlays via `powrprof.dll` (`PowerGetOverlaySchemes`, `PowerGetActualOverlayScheme`, `PowerGetEffectiveOverlayScheme`).
- [x] **T010** Implement native Win32 `PowerSetActiveOverlayScheme` switching for Efficiency (`961cc777-...`), Balanced (`00000000-...`), and Best Performance (`ded574b5-...`) overlays with post-apply verification.
- [x] **T011** Detect `AMD Power Slider` subgroup (`c763b4ec-0e50-4b6b-9bed-2b92a6ee884e`) and `Overlay` setting (`7ec1751b-60ed-4588-afb5-9819d3d77d90`) support via `powercfg` before reading/adjusting AC/DC indices.
- [x] **T012** Support fallback `powercfg /setactive` switching on non-Modern-Standby systems that expose traditional `SCHEME_MAX` / `SCHEME_MIN` / `SCHEME_BALANCED` plans.
- [x] **T013** Ensure power-plan and overlay transitions verify actual active state after applying and report honest failure if Windows rejects a change.
- [x] **T014** Guarantee power transitions never alter sleep S0/Hibernate policies unexpectedly or disable AMD PMF/CPPC thermal controllers.

## 3. Everyday, Gaming & Development Profiles (T015–T021)

- [x] **T015** Enforce `Everyday` as the default fallback profile with predictable balanced behavior, normal notification sounds, and safe non-destructive defaults.
- [x] **T016** Enhance `Gaming` profile to apply configured AC/DC power preference, refresh rate, Game Mode (`AllowAutoGameMode=1`), GameDVR suppression (`GameDVR_Enabled=0`, `AppCaptureEnabled=0`), and optional notification muting.
- [x] **T017** Wire `Gaming` optional app-closing (`gamingCloseApprovedApps`) with explicit user confirmation when `promptBeforeClosingGamingApps` is enabled, never killing Docker or Ollama.
- [x] **T018** Enhance `Development` profile to preserve developer workflow, detect installed dev tools (`code`, `cursor`, `git`, `python`, `node`, `wsl`, `wt`, `docker`, `ollama`) dynamically instead of hardcoding assumptions.
- [x] **T019** Replace hardcoded `COM3` check in `Development` and `SystemStatus.ps1` with dynamic active serial COM port discovery (`SerialPort.GetPortNames()` / `Get-PnpDevice`).
- [x] **T020** Guarantee `Development` and all other profiles never auto-start or force-kill Docker Desktop or Ollama workloads unless explicitly requested by the user.
- [x] **T021** Add `Custom` profile support in `config.json`, `ProfileEngine.ps1`, `profiles/custom.ps1`, and UI so user-defined behavior persists cleanly alongside Everyday, Gaming, and Development.

## 4. Independent Power Preferences: Battery Saver, Balanced, Performance & Custom (T022–T028)

- [x] **T022** Decouple standalone Power Mode selection (`Battery Saver`, `Balanced`, `Performance`, `Custom`) from profile cards so power mode can be adjusted independently at any time.
- [x] **T023** Map `Battery Saver` preference cleanly to Windows Efficiency overlay (`961cc777-...`) and optional low-power behavior when supported.
- [x] **T024** Map `Balanced` preference cleanly to standard Windows Balanced overlay (`00000000-...`) without forcing aggressive throttling or max clocks.
- [x] **T025** Map `Performance` preference cleanly to Best Performance overlay (`ded574b5-...`) when supported by hardware/Windows power subsystem.
- [x] **T026** Implement `Custom` power preference storing user-defined AC/DC overlay mode, refresh rate, and notification/gaming flags without overwriting built-in profile presets unless saved.
- [x] **T027** Expose live active Power Preference state in both UI header/controls and system tray submenu.
- [x] **T028** Persist manual independent power preference adjustments in `config.json` and log transitions in `logs/modeswitch.log`.

## 5. Separate Plugged-In (AC) & Battery (DC) Configurations (T029–T034)

- [x] **T029** Extend `config.json` profile schema with independent `ac` (Plugged-In) and `dc` (On Battery) sections for every profile (`Everyday`, `Gaming`, `Development`, `Custom`).
- [x] **T030** Store per-source (`ac` / `dc`) Power Mode preference and target Refresh Rate (plus optional notification/gaming overrides) cleanly per profile.
- [x] **T031** Detect real-time AC vs DC power source reliably using `SystemInformation.PowerStatus.PowerLineStatus` without WMI/PowerShell polling.
- [x] **T032** Resolve active profile settings dynamically for current power line state (`Online` -> `ac`, `Offline` -> `dc`) during every profile switch.
- [x] **T033** Re-evaluate and apply the active profile's AC or DC configuration automatically on charger plug/unplug events when enabled.
- [x] **T034** Display separate Plugged-In and Battery configuration editors in Settings so users can tune AC and DC independently per profile.

## 6. Supported Display Refresh-Rate Switching (T035–T040)

- [x] **T035** Enumerate supported display modes and refresh rates for the current resolution via Win32 `EnumDisplaySettingsEx` (`48`, `60`, `75`, `100`, `120` Hz verified at `2880x1800`).
- [x] **T036** Validate target refresh rates against detected hardware capabilities before attempting any mode change; reject unsupported rates (`360 Hz` verified rejected).
- [x] **T037** Implement `SetDisplayRefreshRate(int hz)` via Win32 `ChangeDisplaySettingsEx` preserving resolution, color depth, orientation, and monitor layout.
- [ ] **T038** Verify actual display refresh rate (`60 Hz <-> 120 Hz`) via `EnumDisplaySettingsEx(ENUM_CURRENT_SETTINGS)` in an interactive `WinSta0\Default` user desktop session *(note: code verifies post-apply rate, but background runner desktop returns `DISP_CHANGE_FAILED = -1` so live `120 Hz` transition still needs interactive desktop run)*.
- [x] **T039** Handle non-interactive/headless session limits (e.g. `DISP_CHANGE_FAILED = -1` outside active input desktop) cleanly with clear diagnostic logging.
- [x] **T040** Expose supported refresh rates in the Profiles view, per-profile AC/DC settings, and System Tray quick-switch menu.

## 7. Automatic Profile Switching (Apps, Charger State & Battery Thresholds) (T041–T048)

- [x] **T041** Design lightweight `AutomationService` driven by `SystemEvents.PowerModeChanged`, `SystemEvents.DisplaySettingsChanged`, and a low-overhead timer.
- [x] **T042** Implement charger-state automation rules (optional profile switch on AC connect / DC disconnect, plus AC/DC sub-config re-application).
- [ ] **T043** Implement battery-threshold automation *(implemented with hysteresis in `AutomationService.cs`; live battery discharge test below `<=20%` not simulated in this pass)*.
- [x] **T044** Implement application process rules matching running processes (case-insensitive process name without `.exe`) to target profiles (`Gaming`, `Development`, `Everyday`, `Custom`).
- [x] **T045** Establish deterministic automation priority order: Battery Threshold / Critical Rule > Active App Rule > Charger AC/DC Rule.
- [x] **T046** Debounce rapid rule transitions and serialize switches through `SemaphoreSlim` so concurrent events never launch overlapping switches.
- [x] **T047** Restrict process scanning to run only when application rules and automation are enabled, avoiding idle CPU wakeups.
- [x] **T048** Log every automatic switch trigger with clear reason (`AppRule:<proc>`, `BatteryLow:<pct>%`, `PowerSource:<AC|DC>`).

## 8. Manual Automation Overrides & Previous-Profile Restoration (T049–T054)

- [x] **T049** Capture `autoReturnProfile` before any automatic switch so manual baseline profile before the rule triggered is never lost.
- [x] **T050** Automatically restore the pre-rule profile when a triggering application closes (if no higher-priority rule remains active and user has not overridden).
- [x] **T051** Detect manual profile selection while an automation rule is active and activate a non-intrusive `ManualOverride` state so automation does not fight user choice.
- [x] **T052** Clear or reset `ManualOverride` cleanly when the triggering condition ends, user clicks Resume Automation, or charger rule resets.
- [x] **T053** Add explicit `Pause / Resume Automation` toggle accessible in both main UI header/Automation view and system tray menu.
- [x] **T054** Implement reliable `Restore Previous Profile` action in UI, tray menu, and `ProfileEngine.ps1` (`Restore-PreviousProfile`).

## 9. Modern, Responsive Dark Graphite UI with Green Accents (T055–T062)

- [x] **T055** Adopt `app.manifest` and `SetProcessDpiAwarenessContext` (Per-Monitor V2) in `Program.cs` for crisp rendering on 2880x1800 high-DPI displays.
- [x] **T056** Design cohesive Dark Graphite palette (`#0F1012` canvas, `#17191D` cards, `#2E323A` borders) with Emerald Green accents (`#10B981` / `#34D399`).
- [x] **T057** Build clean segmented navigation (`Profiles`, `Dashboard`, `Automation`, `Settings`) within a responsive `TableLayoutPanel` shell that scales smoothly on resize.
- [x] **T058** Upgrade `ProfileCard` for `Everyday`, `Gaming`, `Development`, and `Custom` with hover/active/disabled visual states, keyboard navigation (`Enter`/`Space`), and zero GDI handle leaks.
- [x] **T059** Add quick action bar for Independent Power Mode (`Battery Saver`, `Balanced`, `Performance`, `Custom`), Refresh Rate selector, AC/Battery badge, and `Restore Prev` / `Auto` controls.
- [x] **T060** Eliminate UI thread blocking by making all profile switches, refresh/power actions, baseline captures, and initial capability detection asynchronous.
- [x] **T061** Surface clear inline status feedback and actionable error/log prompts when any backend or hardware operation cannot be applied.
- [x] **T062** Update `assets/generate_icons.ps1` and generate `assets/custom.ico` cleanly matching the graphite/emerald aesthetic alongside everyday/gaming/development icons.

## 10. System Monitoring Dashboard (T063–T069)

- [x] **T063** Replace WMI/PowerShell monitoring in UI with fast in-process Win32 APIs (`GetSystemTimes`, `GlobalMemoryStatusEx`, `SystemInformation.PowerStatus`).
- [x] **T064** Display real-time CPU utilization % and RAM usage (`Used GB / Total GB` & `%`) without spawning `powershell.exe`.
- [x] **T065** Display live Battery %, AC/Battery power state, charge status, and remaining battery estimate (honestly showing `N/A` when unknown, never fabricating).
- [x] **T066** Display live Active Power Scheme, Active Power Mode Overlay, and Current Display Resolution + Refresh Rate (`Hz`).
- [x] **T067** Display dynamically detected developer tools (`VS Code`, `Cursor`, `Git`, `Python`, `Node`, `WSL`, `Terminal`), active COM ports, and read-only `Docker` / `Ollama` running status (`Off` / `Running` + manual Start/Close buttons only when installed).
- [x] **T068** Display read-only System Safety & Integrity check (`Windows Defender`, `Firewall`, `Windows Update`, `AMD PMF`, `AtlasOS detected`) confirming protected components remain untouched.
- [x] **T069** Adjust telemetry/automation timer interval automatically when main window is hidden/minimized to tray to minimize background footprint.

## 11. System Tray Integration & Optional Startup (T070–T075)

- [x] **T070** Maintain dynamic profile tray icon and tooltip reflecting active profile and AC/DC mode.
- [x] **T071** Expand tray context menu with quick switches for `Everyday`, `Gaming`, `Development`, `Custom`, plus `Restore Previous Profile`.
- [x] **T072** Add tray submenus for independent `Power Mode` (`Battery Saver`, `Balanced`, `Performance`, `Custom`) and supported `Refresh Rate` (`Hz` options detected at runtime).
- [x] **T073** Add `Automation` toggle (`Pause / Resume`) and `Open ModeSwitch` / `Exit` controls in tray menu, disposing icons and handles cleanly on exit.
- [ ] **T074** Verify optional `Start with Windows` setting (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run\ModeSwitch`) across a full Windows reboot/logon cycle *(implementation complete; reboot persistence not executed)*.
- [x] **T075** Support `--minimized` CLI argument (and `startMinimized` / `minimizeToTray` preferences) so autostart opens quietly into the system tray without stealing focus.

## 12. Customizable Settings & Application Rules (T076–T081)

- [x] **T076** Implement in-app per-profile configuration editor allowing customization of AC Power Mode, DC Power Mode, AC Hz, DC Hz, Game Mode, GameDVR, and Notification Sound behavior.
- [x] **T077** Implement Gaming optional app-closer settings editor (manage `gamingCloseApprovedApps` process names + `promptBeforeClosingGamingApps` confirmation toggle).
- [x] **T078** Implement full Application Rules manager UI (add process name or pick from currently running apps, assign target profile, toggle auto-restore on exit, enable/disable or delete rule).
- [x] **T079** Implement Charger & Battery automation rule settings UI (enable charger auto-switch, AC target profile, DC target profile, low-battery threshold `%`, and low-battery target profile).
- [x] **T080** Validate all user inputs (process names, threshold bounds `5..95%`, supported profiles/modes/Hz) before saving `config.json`.
- [x] **T081** Support opening `logs/modeswitch.log` safely from Settings for quick inspection.

## 13. Configuration Backups, Rollback & Original-Settings Restoration (T082–T088)

- [x] **T082** Capture original Windows settings baseline automatically before ModeSwitch's first system modification into `backups/original_baseline.json` (preserving legacy `state_history.json` baseline values).
- [x] **T083** Create timestamped configuration backups in `backups/` automatically before config updates or baseline restoration, with safe retention pruning (max 15 backups).
- [x] **T084** Implement `Backup Config Now` and `Restore Selected Backup` controls restoring `config.json` safely with validation.
- [x] **T085** Implement `Rollback Last Switch` (`Restore Prev`) restoring the previous profile and its recorded power/display/registry state.
- [x] **T086** Implement safe `Restore Original Windows Settings` restoring ONLY captured values (`ActiveScheme`, `OverlayScheme`, `GameMode`, `GameDVR`, `AppCapture`, `NotificationSound`, `RefreshRate`, `Autostart`) without guessing `.wslconfig` or registry defaults.
- [x] **T087** Store whether captured registry values originally existed (`existed: true/false`) so restoration removes keys ModeSwitch created rather than writing synthetic values.
- [x] **T088** Record every backup, rollback, and baseline restoration event in `logs/modeswitch.log` and `state_history.json`.

## 14. AtlasOS & Windows 11 Compatibility (T089–T094)

- [x] **T089** Detect AtlasOS presence (`C:\Windows\AtlasModules`) and Windows 11 version/build gracefully without failing on standard Windows 11 or AtlasOS variants.
- [x] **T090** Ensure ModeSwitch never disables or alters Windows Defender, Windows Firewall, Windows Update, BitLocker, or AMD PMF/CPPC/chipset services.
- [x] **T091** Ensure ModeSwitch never invokes AtlasOS timer-resolution tools, telemetry/package scripts, or deletes user files/WSL distributions/Docker/Ollama data.
- [x] **T092** Handle missing or AtlasOS-trimmed registry keys/services cleanly with try/catch guards and fallback probes (no unhandled exceptions).
- [x] **T093** Make `core/SystemStatus.ps1` resilient when WMI/CIM (`Get-CimInstance`) or SCM (`Get-Service`) is restricted (e.g., sandboxed/limited environments) using `.NET`/`Win32` fallbacks.
- [x] **T094** Keep application execution strictly `asInvoker` (no forced UAC elevation prompts) while handling permission-restricted system actions honestly.

## 15. Performance Optimization, Security & Testing (T095–T100)

- [x] **T095** Eliminate repeated `powershell.exe` spawning during idle monitoring, dashboard refreshes, AC/DC event handling, and process-rule polling.
- [x] **T096** Enforce strict input allowlists and PowerShell Base64/escaping boundaries (`ProfileName`, `PowerMode`, `RefreshRate`, `ProcessName`) to prevent command/script injection.
- [x] **T097** Ensure atomic file writes (`.tmp` + replace) and thread-safe locking for `config.json`, `state_history.json`, `backups/`, and `logs/modeswitch.log`.
- [x] **T098** Rewrite `test_modeswitch.ps1` as a portable, non-destructive verification suite (capturing original state, testing Everyday/Gaming/Development/Custom/PowerMode/Status/Safety/Rollback, and restoring original state afterward).
- [ ] **T099** Run final interactive visual DPI/resize check, live `60Hz <-> 120Hz` desktop verification, and release build after ChatGPT source review *(automated `csc.exe` `/warn:4`, `VerifyNative.exe` 19/19, `VerifyWinForms.exe` 10/10, and `test_modeswitch.ps1` 11/11 already passed)*.
- [x] **T100** Update `README.md`, `MASTER_TODO.md`, `DEVELOPMENT_LOG.md`, and `HANDOFF.md`, keep source tree free of unnecessary final release executables, and commit/push `dev/comprehensive-pass` to GitHub.
