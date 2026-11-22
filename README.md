# ModeSwitch

A minimal, lightweight profile manager for Windows 11 on the HP OmniBook X Flip 16 (AMD Ryzen AI 7 350 / Radeon 860M / AtlasOS).

## Architecture
- **Frontend:** Compiled native Windows executable (`ModeSwitch.exe`) written in C# (.NET WinForms with custom-drawn double-buffered controls).
- **Backend:** Modular, idempotent PowerShell engine (`core/` and `profiles/`).
- **Communication:** Non-blocking asynchronous task execution (`BackendBridge.cs`). The UI never freezes or stutters during profile transitions.

## Profiles
1. **EVERYDAY**: "For your everyday tasks." Balanced power, standard notifications, smooth responsiveness.
2. **GAMING**: "Optimized for gaming." Best performance power overlay, Game Mode ON, GameDVR suppressed.
3. **DEVELOPMENT**: "Ready to build something." WSL2 memory capped at 8GB, COM3 ESP32 active, on-demand AI services.

## Compilation from Source
To compile `ModeSwitch.exe` using the native Windows C# compiler:
```cmd
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /win32icon:assets\everyday.ico /out:ModeSwitch.exe /reference:System.Windows.Forms.dll,System.Drawing.dll,System.dll,System.Core.dll src\BackendBridge.cs src\ProfileCard.cs src\SettingsForm.cs src\MainForm.cs src\Program.cs
```

## Safety & Rollback
- Reversible changes logged in `state_history.json`.
- Settings dialog includes a single-click **Restore Windows Defaults** option.
- Windows Defender, Firewall, and essential AMD/HP drivers remain intact.
