# ModeSwitch

A lightweight Windows profile manager with a native C# WinForms interface and a modular PowerShell backend.

## Interface

- Three spacious workspace cards for Everyday, Gaming and Development.
- Graphite surfaces, restrained emerald accents and clear active-state feedback.
- Responsive three-column layout with consistent spacing and readable descriptions.
- Per-monitor DPI awareness (Windows 10 1703 and later), with system-aware fallbacks.
- Custom-drawn cards use anti-aliasing, high-quality pixel alignment and ClearType text rendering.

## Architecture

- **Frontend:** Native Windows executable written in C# / .NET WinForms.
- **Backend:** Modular PowerShell engine in `core/` and `profiles/`.
- **Communication:** Asynchronous profile transitions through `BackendBridge.cs`.

## Profiles

1. **Everyday:** Balanced power and standard daily-use behavior.
2. **Gaming:** Gaming-focused settings while preserving Windows security and essential services.
3. **Development:** Development-oriented setup with on-demand tooling.

Profile descriptions are informational. The PowerShell scripts remain the source of truth for the exact actions each profile applies.

## Compile from source

Run from the repository root in Command Prompt:

```cmd
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /win32icon:assets\everyday.ico /win32manifest:app.manifest /out:ModeSwitch.exe /reference:System.Windows.Forms.dll,System.Drawing.dll,System.dll,System.Core.dll src\BackendBridge.cs src\ProfileCard.cs src\SettingsForm.cs src\MainForm.cs src\Program.cs
```

## Safety

ModeSwitch should not disable Windows Defender, Windows Firewall, Windows Update, essential AMD/HP drivers, or core networking. Profile changes must be reversible and verified before the UI reports success.
