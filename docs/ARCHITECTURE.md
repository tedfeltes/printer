# PNC-1050 Driver Architecture

## Design principle

The PNC-1050 is a **vector pen plotter / CAMM-1 cutter**. This product preserves vector geometry end-to-end. It is **not** a raster printer emulator.

## Pipeline

```
Civil 3D 2026 / AutoCAD 2026
        │  Plot (Page Setup → PNC-1050 → PNC-1050.ctb)
        ▼
Autodesk plotting subsystem (HP-GL/2 vector via PNC-1050.pc3)
        │  plot-to-file → %ProgramData%\PNC1050\spool\*.plt
        ▼
PNC1050.Spooler (user-mode companion service)
        │
        ├─ AutodeskPlotInterface (HP-GL parser / PDF vector extract)
        ├─ VectorGeometryEngine
        ├─ CoordinateTransform + Calibration
        ├─ PenManager
        ├─ CAMMGL3Encoder (Mode 2)
        ├─ SerialTransport (USB-to-RS-232C COM port)
        ├─ Archive vector PDF → spool\PDF\<job>.pdf
        ├─ PlotQueue / Diagnostics / Logging
        └─ Configuration (per-machine profiles)
        ▼
Roland PNC-1050 (CAMM-GL III)
```

Dropping a Civil 3D **vector PDF** into the spool root (not `PDF\`) also runs the same pipeline after path extraction.

## Why not a kernel printer driver?

Windows 11 requires signed kernel drivers. A specialized vector plotter does not need kernel mode. The companion spooler:

- Keeps Secure Boot / driver signature enforcement intact
- Appears to Civil 3D users as a normal plotter (`PNC-1050` in the Plot dialog)
- Preserves HP-GL vectors (no XPS/GDI rasterization)

## Module map

| Module | Responsibility |
|--------|----------------|
| Core | Units, errors, device constants |
| Geometry | Lines, polylines, arcs, circles, hatch, bounds |
| Transform | Scale/rotate/mirror/offset (testable independently) |
| Calibration | Measured→factor calculation, pattern |
| Pens | Color/lineweight → pen 1–8; **pen sort** before encode |
| Paper | Letter/Legal/11×17/custom, printable area |
| MachineAbstraction | Protocol-independent commands |
| CammGl3 | Documented Mode 2 encoder + ESC. device control |
| Serial | Controlled COM transmission |
| AutodeskPlot | HP-GL parse, preview SVG, path discovery |
| Configuration | Multi-machine JSON store |
| PlotQueue / Diagnostics / Logging | Operations UX |
| Spooler / Utilities | Runtime + config/calibration/diagnostics CLIs |

## Future devices

`IPlotterMachine` isolates CAMM-GL III. Future HP-GL or other Roland CAMM devices plug in without rewriting geometry.
