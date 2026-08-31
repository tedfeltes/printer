# Installation / Uninstallation

## Requirements

- Windows 11 64-bit
- .NET 8 Desktop Runtime
- USB-to-RS-232C adapter (RS-232C signaling, full handshake)
- Roland PNC-1050
- Autodesk Civil 3D 2026 and/or AutoCAD 2026 (for CTB/PC3 integration)

## Installer design

`Install-PNC1050.ps1` follows the same operational sequence as the classic
Roland Driver Installer (`setup.ini` driven):

1. Welcome  
2. License  
3. Resolve model from `setup.ini` `[ROLAND]` → section (`PNC1050`)  
4. Read `Port`, `TimeOut`, `CopyFiles`, `DataSection` (`DriverFile` / `ConfigFile`)  
5. Copy publish tree + `CopyFiles` payloads (including `@PNC1050.RPD` / INF / DCF)  
6. Register plotter assets (PC3 / plotter XML) and CTB (Replace / Keep / AsCopy)  
7. Enumerate **COM / LPT / USB** ports (`EnumPorts`)  
8. Apply `Port=,9600,N,8,1,H` with **`SetDefaultCommConfig`** (Hardware handshake)  
9. Write `%ProgramData%\PNC1050\devices.json`  
10. Finish — Start Menu shortcut; optional spooler at logon / connection test  

Canonical Port string (same as DCF / your installer parser):

```text
Port=,9600,N,8,1,H
```

| Field | Meaning |
|-------|---------|
| (empty) | Prefer any COM (installer prompts / auto-picks) |
| 9600 | Baud |
| N | Parity None (`O` Odd, else Even) |
| 8 | Data bits |
| 1 | Stop bits (`1.5` / `2` also accepted) |
| H | Hardware flow (`X` = Xon/Xoff, else None) |

`TimeOut=45` → serial read/write timeout 45×1000 ms (minimum 3000 ms).

## Quick install

```powershell
# From repo (admin PowerShell)
.\installer\Publish-Release.ps1
.\installer\Install-PNC1050.ps1

# Non-interactive example
.\installer\Install-PNC1050.ps1 -NonInteractive -PortName COM5 -StartSpoolerAtLogon
```

## Default paths

| Item | Path |
|------|------|
| Config | `%ProgramData%\PNC1050\devices.json` |
| Spool | `%ProgramData%\PNC1050\spool` |
| Logs | `%ProgramData%\PNC1050\logs` |
| Binaries | `%ProgramFiles%\PNC1050\` |
| Device refs | `%ProgramFiles%\PNC1050\device\` (RPD/INF/DCF copies) |
| setup.ini | `%ProgramFiles%\PNC1050\setup.ini` |

## Uninstall

```powershell
.\installer\Uninstall-PNC1050.ps1
.\installer\Uninstall-PNC1050.ps1 -RemoveSettings
```

Or: Windows Settings → Apps → **PNC-1050 Windows 11 Native Plotting Driver** → Uninstall.

Calibration / devices.json are kept unless `-RemoveSettings` is used.
COM defaults written by `SetDefaultCommConfig` remain until changed again.
