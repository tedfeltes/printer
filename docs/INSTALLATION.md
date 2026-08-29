# Installation / Uninstallation

## Requirements

- Windows 11 64-bit
- .NET 8 Desktop Runtime
- USB-to-RS-232C adapter (RS-232C signaling)
- Roland PNC-1050
- Autodesk Civil 3D 2026 and/or AutoCAD 2026 (for CTB/PC3 integration)

## Install steps

1. Welcome
2. License
3. Install driver components (spooler, libraries)
4. Install PNC-1050 device configuration (`.pc3` + plotter XML)
5. Install PNC-1050.ctb (prompt if exists: Replace / Keep / PNC-1050-2.ctb)
6. Install configuration, calibration, and diagnostics utilities
7. Detect COM ports
8. Configure PNC-1050 (baud 9600 8-N-1 Hardware)
9. Test communication
10. Finish — optionally start spooler at logon

## Default paths

| Item | Path |
|------|------|
| Config | `%ProgramData%\PNC1050\devices.json` |
| Spool | `%ProgramData%\PNC1050\spool` |
| Logs | `%ProgramData%\PNC1050\logs` |
| Binaries | `%ProgramFiles%\PNC1050\` |

## Uninstall

Windows Settings → Apps → **PNC-1050 Windows 11 Native Plotting Driver** → Uninstall.

The uninstaller removes binaries and the Windows service. It retains calibration JSON unless you choose Remove settings.
