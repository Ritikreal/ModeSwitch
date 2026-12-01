# ModeSwitch

A lightweight Windows desktop utility for switching between Everyday, Gaming and Development profiles.

## Current status

The project is being repaired and redesigned. The current repair branch improves the WinForms layout, fixes PowerShell command invocation, makes profile failures visible, removes machine-specific project paths, and avoids destructive "restore defaults" guesses.

**Do not treat a successful build as proof that system changes were applied.** Verify profile transitions on the target PC and inspect `logs/modeswitch.log`.

## Architecture

- **UI:** C# WinForms, .NET Framework 4.x.
- **Backend:** Windows PowerShell profile engine in `core/`.
- **Profiles:** Individual scripts in `profiles/`.
- **Configuration:** `config.json` stores the last successfully selected profile.
- **Runtime logs:** `logs/modeswitch.log` (created on demand).

The app invokes Windows PowerShell with an encoded command, avoiding fragile nested command-line quoting. The UI only marks a profile active after the backend returns success and the configuration confirms the selected profile.

## Profiles

- **Everyday:** Activates the Windows Balanced power plan and restores notification sounds. It deliberately leaves WSL, GameDVR, security, services, drivers and background workloads unchanged.
- **Gaming:** Uses the Balanced base power plan, enables Windows Game Mode, disables GameDVR capture, and mutes notification sounds. Optional Discord/Spotify closing is only requested when explicitly enabled.
- **Development:** Uses the Balanced base power plan and checks whether a healthy COM3 serial device is connected. Docker and Ollama are not automatically started or stopped.

Profiles do not disable Defender, Firewall, Windows Update, AMD power/thermal services, networking, audio, Bluetooth or other essential Windows components.

## Build on Windows

Open Command Prompt in the repository root. The legacy .NET Framework C# compiler can build the WinForms executable:

```cmd
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /out:ModeSwitch.exe /reference:System.Windows.Forms.dll,System.Drawing.dll,System.dll,System.Core.dll src\BackendBridge.cs src\ProfileCard.cs src\SettingsForm.cs src\MainForm.cs src\Program.cs
```

If that compiler is unavailable, install the .NET Framework 4.x Developer Pack or use a supported Visual Studio Build Tools installation. The application is not currently a self-contained .NET deployment.

## Run-time folder layout

Keep these paths beside `ModeSwitch.exe`:

```text
ModeSwitch.exe
config.json
assets/
  everyday.ico
  gaming.ico
  development.ico
core/
  ProfileEngine.ps1
  SystemStatus.ps1
profiles/
  everyday.ps1
  gaming.ps1
  development.ps1
logs/                 (created automatically)
```

## Verification checklist

1. Launch the executable from the repository/deployment folder.
2. Confirm all three profile cards render at normal and narrow window sizes.
3. Switch to each profile and verify the status changes only after success.
4. Confirm a deliberately missing/invalid profile script produces a failure, not a false active state.
5. Inspect `logs/modeswitch.log` after each transition.
6. Confirm Docker/Ollama are not started or terminated by profile changes.
7. Confirm Windows Defender, Firewall, Windows Update, AMD PMF/CPPC, audio and networking remain untouched.

## Safety and limitations

- No BitLocker or Device Encryption changes.
- No disabling Windows security, essential services or drivers.
- No deletion of user files, WSL distributions, Docker data, Ollama models or containers.
- No force-killing active Docker or Ollama workloads.
- The former "Restore Windows Defaults" action was removed because no reliable pre-change snapshot exists. Guessing registry defaults or blanking a user's `.wslconfig` is not a safe rollback strategy.
- A true rollback feature requires capturing each original value before the first change and restoring only values ModeSwitch itself changed.

## Development

See [DEVELOPMENT_LOG.md](DEVELOPMENT_LOG.md) for changes and verification status.


## Next development specification (2026-12-01)

The following is the intended product roadmap, not a list of implemented features. Preserve the current working architecture unless a measured limitation requires a change.

### Workspace and workflow

New local project location: `%USERPROFILE%\Documents\Projects\ModeSwitch`. Resolve runtime resources relative to the executable or configured application data directory, not the old Tools folder. Audit shortcuts, startup registrations and scheduled tasks for stale paths.

Work on `repair/ui-backend-pass` only; do not merge to main or force push. GitHub is the shared review and handoff workspace.

```cmd
cd /d "%USERPROFILE%\Documents\Projects\ModeSwitch"
git status
git switch repair/ui-backend-pass
git pull --ff-only origin repair/ui-backend-pass
```

### Target profiles

| Setting | Everyday (default) | Gaming | Development |
|---|---|---|---|
| Power preference | Balanced | Performance when supported | Balanced or Performance |
| Display | Supported adaptive or user-selected rate | 120 Hz if supported | User-selected rate |
| Game Mode | Restore user preference | Enabled | Restore user preference |
| Background applications | Normal | Optional user-approved reduction | Normal |
| Docker / Ollama | On demand only | On demand only | On demand only |
| Notifications | Normal | Optional Do Not Disturb | Normal |
| Search indexing | Normal | Optional reversible pause | Normal |
| Defender / Firewall | Enabled | Enabled | Enabled |

Do not force-close applications or stop active workloads. Do not confuse Windows power plans with power-mode overlays; discover supported capabilities, including Modern Standby, and report unavailable controls.

### Independent power management

- Battery Saver, Balanced, Performance and Custom preferences independent of the activity profile.
- Separate AC and battery preferences, supported CPU boost/efficiency settings and display refresh-rate selection.
- Explicit precedence: manual power override takes priority over profile defaults; optional low-battery automation must be user-configured and respect manual override policy.
- Detect actual available plans and refresh rates; preserve OEM AMD thermal/power management. Never use unsupported registry hacks.

### Automation and tray

Opt-in rules for charger connect/disconnect, configured game launches/exits, Roblox Studio and VS Code, low battery (20%, optional 10%), and Windows startup. Restore previous profile after an automatic rule ends. Handle overlapping rules deterministically, debounce events, and provide manual override, pause and exclusions. Add optional startup, tray quick switching and notifications. Avoid intrusive background polling.

### UI and monitoring

Modern native dark graphite interface with green accents, three clear profile cards, verified active state, independent power selector, compact system dashboard and settings. Support DPI scaling, keyboard navigation, accessible contrast, narrow windows, light/dark themes and reduced animations. Keep backend work off the UI thread and display pending/error/partial states.

Monitor CPU, GPU, RAM, battery percentage, charging state, estimated remaining time, battery health, refresh rate and active power settings. Temperatures only where supported. Show unavailable rather than invented readings. Settings should cover General, Power, Automation, Gaming, Development, Appearance, Advanced/Recovery and About.

### Safety and reliability

- Defender and Firewall remain enabled; never enable BitLocker or Device Encryption automatically. Preserve Windows Update and essential services.
- Capture original values before first mutation; journal changes, verify actual state, roll back failed transitions and provide restoration of only app-owned changes. Handle external setting changes without silently overwriting them.
- Serialize profile changes, handle permissions and cancellation, and use least privilege. Never report success solely because a subprocess exited successfully.
- Preserve user files, unsaved work, WSL distributions and development workloads.
- Test on Windows 11 Home / AtlasOS with HP OmniBook X Flip 16, Ryzen AI 7 350, Radeon 860M, 32 GB RAM and 2880x1800 120 Hz display; detect hardware dynamically.

### Performance targets (measure, do not claim without evidence)

Startup under 2 seconds, idle CPU below 0.5% average, idle RAM below 50 MB where practical, ordinary profile transitions in 1–5 seconds, no UI freezing. Prefer event-driven monitoring and avoid repeated PowerShell process launches. Retain native lightweight architecture; avoid Electron or unnecessary services.

### Codex execution roadmap

1. Audit repository, fix paths, build and backend defects.
2. Implement capability-aware power engine and AC/DC policies.
3. Implement reliable profiles, verification and rollback.
4. Redesign UI and add real monitoring.
5. Implement opt-in automation and tray integration.
6. Test permissions, AtlasOS compatibility, battery behavior, performance and recovery.
7. Prepare release documentation and installation workflow.

Create MASTER_TODO.md with 100 actionable tasks spanning these areas. Implement in dependency order, continue independent work when blocked, use existing skills and RTK where useful, and avoid unnecessary rewrites or repeated full-repo dumps. Use safe tests and restore temporary system changes. Track verified, partial, unverified and blocked work separately. Update README.md, MASTER_TODO.md, DEVELOPMENT_LOG.md and HANDOFF.md; commit and push coherent source checkpoints. Report exact branch, commit SHA, files, tests and remaining risks. Final executable release requires source review; temporary test builds are allowed.

```cmd
git add -A
git commit -m "chore: ModeSwitch development checkpoint"
git push origin repair/ui-backend-pass
git log -1 --oneline
```
