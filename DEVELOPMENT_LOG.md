# Development Log

## 2026-11-23 - Repair and redesign pass

### Changes made
- Created branch `repair/ui-backend-pass` from `main` to keep the original uploaded version intact.
- Rebuilt the main WinForms window around a responsive table layout with clearer hierarchy, evenly sized profile cards, consistent spacing and a compact status footer.
- Fixed the PowerShell bridge by using UTF-16LE Base64 encoded commands instead of fragile nested quoting.
- Added profile-name validation, a 60-second process timeout and exit-code-based success reporting.
- Reworked the profile engine so it updates `config.json` only after a profile script explicitly returns success.
- Made configuration and log paths relative to the application directory instead of hardcoding a specific Windows username/project folder.
- Removed automatic WSL configuration changes from Everyday and Development in this repair pass. The profile switch should not overwrite a user's WSL configuration without a captured baseline.
- Kept Docker and Ollama manual. Profile switching does not start or force-stop either workload.
- Removed the misleading "Restore Windows Defaults" action. Without a captured baseline, restoring guessed registry values or blanking `.wslconfig` is unsafe.
- Replaced the settings window with a smaller, honest settings panel.
- Updated README with the current behaviour, deployment layout, build command, safety constraints and verification checklist.

### Known limitations / not yet verified
- The source changes have been committed to the repair branch on GitHub, but have **not yet been compiled or executed on the target Windows laptop**.
- Profile transitions still require local verification with Windows PowerShell and the actual device.
- The current app remains a framework-dependent WinForms executable, not a self-contained deployment.
- The legacy settings UI does not yet include a captured-baseline rollback system.
- A complete UI screenshot/resize pass and backend integration tests remain to be run locally.

### Safety invariants
- Do not enable BitLocker or Device Encryption.
- Do not disable Defender, Firewall, Windows Update, AMD PMF/CPPC, essential services, networking, audio or drivers.
- Do not delete WSL distributions, Docker images/containers/volumes, Ollama models or user data.
- Do not force-kill Docker or Ollama processes.
- Do not claim a profile is active unless the backend reports success and the persisted state confirms it.
