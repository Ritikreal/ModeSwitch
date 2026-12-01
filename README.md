# ModeSwitch

A lightweight Windows 11 profile manager for the HP OmniBook X Flip 16 (Ryzen AI 7 350, Radeon 860M, AtlasOS), built around **Everyday**, **Gaming** and **Development** modes.

> **Status:** Active development. The current app has basic profile switching; the features described as *planned* below are not yet verified or fully implemented. Development is performed on [`repair/ui-backend-pass`](https://github.com/Ritikreal/ModeSwitch/tree/repair/ui-backend-pass), not `main`.

## Architecture

- **Frontend:** Native C# Windows Forms application (.NET Framework 4.x), with custom-drawn, double-buffered UI controls.
- **Backend:** PowerShell profile engine in `core/` with individual scripts under `profiles/`.
- **Communication:** Asynchronous backend execution via `BackendBridge.cs`; profile status is confirmed only after successful verification.
- **Diagnostics:** Logs and configuration files for troubleshooting.

## Profiles

| Mode | Purpose | Current repair-branch behavior |
|---|---|---|
| **Everyday** | “For your everyday tasks.” | Balanced power and standard notifications |
| **Gaming** | “Optimized for gaming.” | Balanced base plan, Game Mode enabled, GameDVR capture disabled, notification sounds muted |
| **Development** | “Ready to build something.” | Balanced base plan and COM3 device health check; Docker and Ollama are not automatically started |

**Planned:** capability-aware performance preferences, independently selected battery/power options, supported 60/120 Hz refresh-rate control, optional on-demand WSL/Docker/Ollama integration and more reliable transition/rollback behavior. An 8 GB WSL2 limit is an *option to investigate*, not an unconditional setting.

## Roadmap

- **Power controls:** Battery Saver, Balanced, Performance and Custom preferences, with independent AC and battery settings.
- **Automation:** Optional charger, battery threshold, app launch/exit and Windows startup triggers; manual overrides and rule precedence.
- **UI:** Responsive dark graphite interface with green accents, three profile cards, power selector, dashboard, settings and system tray.
- **Monitoring:** CPU, GPU, memory and battery status, with sensor data shown only when supported.
- **Reliability:** Verified setting application, logs, backup/rollback of settings owned by ModeSwitch, and resilient error handling.
- **Performance:** Lightweight, responsive and event-driven operation; targets are measured during testing, not assumed.

See the [development-branch README](https://github.com/Ritikreal/ModeSwitch/blob/repair/ui-backend-pass/README.md) for detailed requirements and the implementation workflow.

## Compilation from source

From the repository root on Windows, using the .NET Framework C# compiler:

```cmd
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /out:ModeSwitch.exe /reference:System.Windows.Forms.dll,System.Drawing.dll,System.dll,System.Core.dll src\BackendBridge.cs src\ProfileCard.cs src\SettingsForm.cs src\MainForm.cs src\Program.cs
```

If the compiler is unavailable, install a compatible .NET Framework Developer Pack or Visual Studio Build Tools.

## Safety & rollback

- Never disable Microsoft Defender, Windows Firewall, essential AMD/HP drivers or Windows Update.
- Do not automatically enable BitLocker / Device Encryption.
- Do not force-kill apps with unsaved work or automatically start/stop Docker or Ollama.
- **“Restore Windows Defaults” is not considered safe without a captured baseline.** The repair branch removed that legacy operation; a future restore option must restore only values the application previously saved and changed.
- A successful build does **not** prove a system setting was applied. Test and inspect logs on the target PC.

## Development

Clone or move the entire repository, including its `.git` directory, to `%USERPROFILE%\Documents\Projects\ModeSwitch`. Work on the dedicated repair branch:

```cmd
cd /d "%USERPROFILE%\Documents\Projects\ModeSwitch"
git switch repair/ui-backend-pass
git pull --ff-only origin repair/ui-backend-pass
```

For current work and verification notes, see [DEVELOPMENT_LOG.md](https://github.com/Ritikreal/ModeSwitch/blob/repair/ui-backend-pass/DEVELOPMENT_LOG.md).
