# ModeSwitch 0.9.0 beta 3

**Prerelease — experimental, not verified as a stable release on real laptops.**

- Native WinForms AMOLED Black UI with compact Switcher and Detailed modes
- Four profiles with independent AC/DC settings and hardware-aware power/refresh controls
- Configurable idle sleep: Gaming defaults to Never, Development to 30 minutes, Everyday to 30 minutes on AC and 15 minutes on battery; all editable in Settings
- Optional experimental 15-second app-managed sleep; **disabled by default**, requires the app running and manual confirmation
- Native memory cleaning adapted from Mem Reduct. Manual trigger only; low-priority standby cache selected by default, aggressive options opt-in. Administrator rights required to execute memory cleaning
- Protection for original sleep settings; restore original Windows settings through Settings
- Improved switching path by avoiding duplicate power-mode changes and no-op refresh-rate requests
- Portable ZIP containing the app, profile scripts, icon assets, license and notices

## Compatibility

Designed for Windows 10/11 with .NET Framework 4.8 on x64 hardware. Older laptops can use the same app when they run supported Windows versions. Legacy power schemes are a fallback where modern overlays do not exist. Windows 7/8/8.1, Windows on ARM, and multi-monitor mode switching are **not fully validated**.

## Important safety notes

Memory cleanup is not a guaranteed speedup. Emptying caches can increase disk IO, cause stutter, and reduce performance. Do not enable aggressive cleanup or 15-second idle sleep for routine work.

No unsigned EXE should be mistaken for a Microsoft/HP-certified utility. GitHub Actions builds are **not code-signed**. Windows SmartScreen may warn. Always verify the official repository, release provenance and ZIP SHA256.

## License

GPL-3.0. Includes code based on Mem Reduct (c) Henry++ 2011–2026. See `LICENSE` and `THIRD_PARTY_NOTICES.md`.

## Distribution

Official portable ZIP: GitHub Releases for tag `v0.9.0-beta.3`. The ZIP is assembled on a Windows GitHub Actions runner and its checksum is supplied as `SHA256SUMS.txt`. The installation is portable: extract all files, then run `ModeSwitch.exe`.

The beta does not update or overwrite the existing installed executable, and the branch `main` remains unchanged until hardware testing and review.

### EXE distribution

Setup EXE installs into the current user's LocalAppData and adds a Start menu shortcut. Portable EXE is a self-extracting package into a separate LocalAppData folder, without an uninstaller; it is not a true single-binary runtime. Existing config and baseline files are retained. ZIP remains available. Restore original system settings before uninstalling. All packages are unsigned.

Beta 3 corrects the profile resolver hashtable and adds Windows PowerShell syntax validation to CI.
