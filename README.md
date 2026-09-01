# PNC-1050 Windows 11 Native Plotting Driver

Proprietary Windows 11 vector plotting solution for the **Roland PNC-1050**, integrated with **Autodesk Civil 3D 2026** / **AutoCAD 2026**.

```
Civil 3D 2026 → Plot → PNC-1050 → Driver → USB-to-RS-232C → Physical pen plot
```

No manual DWG/PLT editing, DOS, VMs, or third-party Roland apps required.

## Quick start (developers)

```bash
dotnet build PNC1050Driver.sln -c Release
dotnet test  PNC1050Driver.sln -c Release
dotnet run --project src/PNC1050.ControlPanel   # Win95-style configuration / queue GUI
dotnet run --project src/PNC1050.Spooler -- --plot assets/test-drawings/PNC_TEST_01.plt --paper 11x17 --dry-run
```

## Control Panel GUI

`PNC1050.ControlPanel` is a dedicated **Windows 95-styled** configuration and plot-queue application (teal desktop chrome, navy title bar, 3D beveled buttons, pixel icons, splash marquee/progress). Tabs: General, Communication, Paper, Calibration, Pens, Advanced, Plot Queue, Diagnostics.

## Install steps

See [Installation](docs/INSTALLATION.md). The installer is `setup.ini`-driven (same flow as the classic Roland installer: Port / CopyFiles / EnumPorts / SetDefaultCommConfig).

```powershell
.\installer\Publish-Release.ps1
.\installer\Install-PNC1050.ps1
```

## Documentation

- [Architecture](docs/ARCHITECTURE.md)
- [CAMM-GL III protocol](docs/CAMM-GL3-PROTOCOL.md)
- [Command / serial / pen / paper logic](docs/COMMAND-AND-SERIAL-LOGIC.md)
- [Roland RWD-029 reference](docs/ROLAND-RWD-029.md) (official INF/RPD/README facts)
- [CAMM-1 serial Port strings](docs/CAMM1-SERIAL-PORTS.md) (baud / handshake / per-model table)
- [TCP↔serial bridge](docs/TCP-SERIAL-BRIDGE.md) (office LAN / device server)
- [User manual](docs/USER-MANUAL.md)
- [Installation](docs/INSTALLATION.md)
- [Troubleshooting](docs/TROUBLESHOOTING.md)
- [Developer guide](docs/DEVELOPER.md)

## Acceptance target

Clean Windows 11 PC → install → configure COM → Civil 3D selects **PNC-1050** + **PNC-1050.ctb** + **11×17** → Plot → calibrated physical output.
