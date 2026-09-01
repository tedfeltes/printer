# PNC-1050 Windows 11 Plotting Driver — User Manual

## What you get

Plot from **Civil 3D 2026** / **AutoCAD 2026** directly to a Roland **PNC-1050** over a **USB-to-RS-232C** adapter — no DWG conversion, no DOS, no VM, no manual CAMM-GL typing.

## Control Panel (GUI)

Launch **PNC-1050 Control Panel** (`PNC1050.ControlPanel.exe`) for a Windows 95-style UI:

- Save / Test Connection / COM ports / calibration / pen table
- Plot queue with live status
- Diagnostics and communication log
- Animated splash (hourglass + chunky progress bar)

CLI utilities remain available for scripting and headless use.

## Workflow

1. Install the driver package.
2. Connect USB-to-RS-232C adapter (true RS-232C levels).
3. Connect serial cable to PNC-1050; power on; load paper; select **Pen** mode (pens 1–8).
4. Run **PNC-1050 Control Panel** → Communication:
   - **LocalSerial** + COM port, or
   - **TcpRaw** to an office bridge / serial device server (see [TCP-SERIAL-BRIDGE](TCP-SERIAL-BRIDGE.md))
   → **Test Connection**.
5. Start **PNC1050 Spooler** (Watch mode) — or install it as a Windows service.
   If using TcpRaw, run **PNC1050.TcpSerialBridge** on the PC that has the USB–RS-232 adapter.
6. Open Civil 3D 2026 → Page Setup:
   - Printer/Plotter: **PNC-1050**
   - Plot style table: **PNC-1050.ctb**
   - Paper: **11x17** (or Letter/Legal/custom)
7. Plot.
8. Spooler sends CAMM-GL to the machine **and** archives a vector PDF under  
   `%ProgramData%\PNC1050\spool\PDF\<job>.pdf`.
9. Measure a known distance; use Calibration Utility if needed.

### Plotting someone else’s Civil 3D PDF

Drop a **vector** PDF (Civil 3D / AutoCAD plot-to-PDF) into the **spool root**  
(`%ProgramData%\PNC1050\spool\`, same folder as `.plt` files — **not** the `PDF\` archive subfolder).  
The spooler extracts stroked paths and plots them. Raster-only PDFs are rejected.

```powershell
PNC1050.Spooler --plot C:\path\to\layout.pdf --paper 11x17
```


## Configuration utility sections

- **General** — device name (supports multiple machines)
- **Communication** — COM, baud, 8-N-1, hardware flow control
- **Paper** — sizes, margins, printable area
- **Calibration** — X/Y scale & offsets
- **Pens** — width/color/enable
- **Advanced** — curve tolerance, buffer chunking, logging

## Out-of-bounds plots

If geometry exceeds the printable area you will see:

```
PLOT EXTENT EXCEEDS PNC-1050 PRINTABLE AREA.
```

Choose Scale to Fit, Continue, or Cancel (spooler job options / future UI).

## Pen sorting (fewer pen changes)

By default the spooler **groups all geometry by pen** before sending CAMM-GL:

1. All Pen 1 vectors  
2. All Pen 2 vectors  
3. … through Pen 8  

So with **P-CHANGE = EFFECT** on the plotter, you typically change pens **once per pen**, not every time colors alternate in the drawing.

In **Advanced** settings (`Pen sort mode`):

| Mode | Behavior |
|------|----------|
| `ByNumber` (default) | Pens 1 → 8 |
| `ByTotalLength` | Longest pen group first |
| `None` | Keep Civil 3D / plot order (more interleaved `SP` prompts) |

## Multiple machines

Create separate profiles (e.g. “PNC-1050 - Office” on COM5, “PNC-1050 - Shop” on COM7) each with its own calibration and pens.
