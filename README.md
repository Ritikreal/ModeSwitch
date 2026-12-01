# ModeSwitch

A lightweight native Windows desktop utility for managing **Everyday**, **Gaming**, **Development**, and **Custom** profiles, independent Windows 11 Power Mode overlays, supported display refresh rates, AC/DC configurations, and rule-based automation without bloating background CPU or touching core OS security.

## Highlights

- **Profiles:** `Everyday` (default), `Gaming`, `Development`, and `Custom` — each with independent **Plugged-In (AC)** and **On Battery (DC)** sub-configurations.
- **Reliable Power Management:** Uses `powrprof.dll` Windows 11 Power Mode Overlays (`Battery Saver` / Efficiency, `Balanced`, `Performance`, plus `Custom`) and `powercfg` scheme probing on Modern Standby (S0) hardware, with fallback to classic power plans on ACPI systems.
- **Supported Display Refresh Switching:** Enumerates valid modes for the active resolution via Win32 `EnumDisplaySettingsEx` and applies/verifies supported refresh rates via `ChangeDisplaySettingsEx`.
- **Automation & Overrides:** Reacts to `SystemEvents.PowerModeChanged` (AC/DC plug/unplug), low-battery thresholds (with hysteresis), and running process rules, while honoring manual user overrides and restoring the previous profile when triggered apps exit.
- **Zero-Polling System Dashboard:** Reads CPU %, RAM usage, battery/AC status, power overlay, display Hz, active COM ports, and installed dev tools directly via Win32/.NET APIs without spawning `powershell.exe`.
- **Safe Backups & Restoration:** Automatically captures `backups/original_baseline.json` before changes, creates timestamped `backups/config_*.json` snapshots, and restores only captured values ModeSwitch owns.

## Safety Guarantees

- **Everyday** is the default profile.
- **Docker and Ollama** remain off unless explicitly started by the user; ModeSwitch never auto-starts or force-kills them.
- **Protected Windows components** — Windows Defender (`WinDefend`), Firewall (`mpssvc`), Windows Update (`wuauserv`), BitLocker, and AMD PMF/CPPC/drivers — are never disabled or altered.
- No hardcoded user paths; all paths resolve relative to the repository/executable directory (`%USERPROFILE%\Documents\Projects\ModeSwitch`).

## Architecture

- **UI & Native System Layer (`src/`):** C# WinForms (.NET Framework 4.x, `asInvoker`, Per-Monitor V2 DPI via `app.manifest`):
  - `Program.cs`, `MainForm.cs`, `ProfileCard.cs`, `Theme.cs`
  - `DashboardPanel.cs`, `AutomationPanel.cs`, `SettingsPanel.cs`
  - `Models.cs`, `NativeSystem.cs`, `ConfigStore.cs`, `BackendBridge.cs`, `AutomationService.cs`
- **PowerShell Backend (`core/`, `profiles/`):**
  - `core/HardwareCapabilities.ps1`, `core/SystemStatus.ps1`, `core/ProfileEngine.ps1`
  - `profiles/everyday.ps1`, `profiles/gaming.ps1`, `profiles/development.ps1`, `profiles/custom.ps1`
- **Configuration & Runtime Artifacts:**
  - `config.json` (profiles, AC/DC settings, custom preferences, automation, app rules)
  - `state_history.json` (captured baseline metadata + bounded profile history)
  - `backups/` and `logs/` (created automatically, gitignored)

## Build on Windows

From the repository root (`%USERPROFILE%\Documents\Projects\ModeSwitch`):

```cmd
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /warn:4 /target:winexe /win32manifest:app.manifest /out:ModeSwitch.exe /reference:System.Windows.Forms.dll,System.Drawing.dll,System.dll,System.Core.dll,System.ServiceProcess.dll,System.Web.Extensions.dll src\Models.cs src\NativeSystem.cs src\ConfigStore.cs src\BackendBridge.cs src\AutomationService.cs src\Theme.cs src\ProfileCard.cs src\DashboardPanel.cs src\AutomationPanel.cs src\SettingsPanel.cs src\MainForm.cs src\Program.cs
```

## Verification

Run the portable PowerShell verification suite (captures current settings and restores them afterward):

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\test_modeswitch.ps1
```

To update Desktop shortcuts for the current repository location:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\create_shortcuts.ps1
```

## Documentation

- [MASTER_TODO.md](MASTER_TODO.md) — 100-task development checklist with status.
- [DEVELOPMENT_LOG.md](DEVELOPMENT_LOG.md) — Chronological engineering log and test evidence.
- [HANDOFF.md](HANDOFF.md) — Review summary, build instructions, and remaining interactive desktop checks.
