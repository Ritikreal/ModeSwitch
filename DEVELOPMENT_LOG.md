# Development Log

## 2026-11-23 — UI refresh and DPI rendering

- Reworked the WinForms main window into a spacious three-column workspace selector.
- Replaced the compact, fixed-coordinate vertical cards with responsive custom-drawn cards.
- Improved typography, spacing, active-state treatment, contrast, hover feedback and status messaging.
- Added process-level Per-Monitor V2 DPI awareness with system-aware fallbacks before WinForms initializes.
- Kept the PowerShell profile engine and profile-switching contract unchanged.
- Validation pending: compile with the repository's documented .NET Framework compiler, launch on the target display, inspect at Windows scaling settings, and run Everyday/Gaming/Development switching tests.
