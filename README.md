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
