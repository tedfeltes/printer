# CAMM-GL / HP-GL, serial, pen & paper logic

How this driver turns Civil 3D HP-GL into PNC-1050 motion: command encoding,
Roland serial policy, and pen/paper handling.

## End-to-end flow

```
HP-GL/PLT (Civil 3D plot-to-file)
  → HpglParser (+ PenManager color→pen)
  → VectorDocument
  → CoordinateTransform + Calibration + PaperLayoutCalculator
  → BoundsChecker
  → PenSorter (group by pen)
  → GeometryToMachine → MachineCommand[]
  → CammGl3Encoder (CAMM-GL III Mode 2 ASCII)
  → SerialTransport (COM, chunked, Hardware handshake)
  → PNC-1050
```

Entry: `PNC1050.Spooler.PlotPipeline` (spool watch or CLI `--plot`).

---

## 1. CAMM-GL / HP-GL command logic

### Units

| Constant | Value | Source |
|----------|-------|--------|
| Software step | **0.025 mm** (40 units/mm) | Manual + RPD `1016dpi` |
| Hardware micro-step | 0.003125 mm | Manual |
| Max area | 335 × 24998 mm | Manual / `DeviceConstants` |

`Units.MmToMachineUnits` rounds away-from-zero for encoder coordinates.

### Input (HP-GL → geometry)

`PNC1050.AutodeskPlot.HpglParser` accepts Civil 3D / AutoCAD plot-to-file streams:

| Parsed | Behavior |
|--------|----------|
| `IN` / `DF` | Reset context |
| `PA` / `PR` | Absolute / relative point mode |
| `PU` / `PD` | Pen up/down + optional coords → moves/lines |
| `SP` | Pen number onto subsequent entities |
| `CI` / `AA` | Circle / arc → geometry entities |

Other HP-GL/2 (labels, PW/PC, fills, etc.) is ignored — vectors only, matching CAMM-1 class behavior.

### Abstract machine commands

`MachineCommand` / `IPlotterMachine` isolate protocol from geometry:

`Initialize`, `SelectPen`, `SetVelocity`, `MoveTo`, `LineTo`, `PenUp`/`PenDown`, `Circle`, `ArcAbsolute`, `SetOrigin`, `Terminate`, …

`GeometryToMachine` always: **Initialize → (SelectPen + polyline path)* → Terminate**.  
Arcs/circles/ellipses are **approximated to polylines** (`CurveApproximator`); native `CI`/`AA` encode APIs exist but are not used on the plot path.

### Output (CAMM-GL III Mode 2)

`CammGl3Encoder` — **Mode 2 only** (panel COMMAND = Mode 2). Mode 1 (`H`/`D`/`M`/…) is not implemented.

**Emitted on every plot:**

| Mnemonic | When |
|----------|------|
| `IN;` | Start |
| `PA;` | Absolute mode |
| `VS{n};` | Velocity (default **10** cm/s, clamp 1–20) |
| `SP{n};` | Pen 1–8 (after sort, once per pen group) |
| `PU x,y;` / `PD x,y;` | Moves / draws |
| `PU;` | Terminate (tool up) |

**Documented in `CommandReference`, not emitted by pipeline:**  
`PR`, `IW`, `SC`, `DF`, `OA`/`OH`/`OI`/`OS`/`OE`, `!PG`, `!ST`, `!NR`, `AR`, native `CI`/`AA` (unless caller uses those encoder methods directly).

**Device control (`DeviceControlProtocol`):**  
`ESC.B` / `.O` / `.E` / `.L` / `.K` / `.J` / `.R`, `ESC.@0;1:` (enable HW handshake via DTR).  
Builders exist; **live `SerialTransport` does not call them yet** (host RTS/CTS is set via .NET `SerialPort` instead).

Typical stream:

```text
IN;PA;VS10;SP1;PU0,0;PD100,0;…;SP2;PU…;PD…;PU;
```

---

## 2. PNC-1050 / Roland serial code

### Defaults (factory / RWD-029 / our profile)

```text
Port = ,9600,N,8,1,H
```

| Setting | Value |
|---------|-------|
| Baud | **9600** (manual allows 150–9600; we ship 9600) |
| Data / Parity / Stop | **8 / None / 1** |
| Handshake | **Hardware** (RTS/CTS + DTR enable) |
| Xon/Xoff | **Unsupported** (`XOnXOffSupported = false`) |
| Chunk size | **256** bytes |
| Inter-chunk delay | **5** ms |
| Read/write timeout | **3000** ms (installer `TimeOut=45` → 45000 ms) |
| Retries | **3** |

### Code map

| Piece | Role |
|-------|------|
| `SerialSettings` | Baud/handshake/chunk; `ApplyTo(SerialPort)` |
| `RolandPortString` | Parse/apply `,9600,N,8,1,H` |
| `SerialTransport` | Open → chunked `WriteControlledAsync` → close |
| `NullSerialTransport` | Dry-run capture |
| `Install-PNC1050.ps1` | `SetDefaultCommConfig` with same H/X flag math |

### Connection test

`TestConnectionAsync`: open COM → write `IN;` → report success.  
Does **not** yet read `OI;` (machine ID) or poll `ESC.B`.

### Cable / panel

- DB-25 on machine; true RS-232C USB adapter; full handshake (not 3-wire-only).
- Panel: I/O serial, **9600**, handshake **HARDWIRE**, **RO-0**, pens **1–8** (not CUTTER) for paper plots.
- `SP n;` + panel **P-CHANGE=EFFECT** for physical pen swaps.

---

## 3. COM / baud / pen / paper handling

### COM selection

1. Installer: `EnumPorts` → filter **COM / LPT / USB** → user picks COM.  
2. Apply Port string via `SetDefaultCommConfig`.  
3. Persist `serial.portName` in `%ProgramData%\PNC1050\devices.json`.  
4. Control Panel / ConfigUtility can re-test and save.

### Baud / handshake changes

Change in Control Panel → Communication (or edit devices.json), then Save.  
Must match the PNC-1050 panel. Prefer leaving **Hardware** at 9600.

### Pens

| Concern | Behavior |
|---------|----------|
| Numbers | **1–8** (`DeviceConstants`) |
| Defaults | `PenManager.CreateDefaultPens()` — widths 0.13–0.70 mm + accent colors |
| Color map | ACI 1–8 → same pen; CTB map JSON for Civil 3D |
| Sort | `PenSortMode`: **ByNumber** (default), `ByTotalLength`, `None` |
| Emit | One `SP n;` before each pen’s geometry block |

Sort runs **after** transform/bounds, **before** CAMM encode — so the operator changes pens once per pen, not interleaved.

### Paper

| Name | Size | Margins |
|------|------|---------|
| `335x1600` | Roland RPD default | **0** |
| `Letter` | 8.5×11 in | 5 mm |
| `Legal` | 8.5×14 in | 5 mm |
| `11x17` | Tabloid (first-class Civil 3D target) | 5 mm |
| Custom / max-width | ≤335 mm carriage | as configured |

- Carriage axis = **min(width, height)** must be ≤ **335 mm**.  
- Portrait → CAD geometry rotated **90°** so the short side stays on the carriage.  
- `PaperLayoutCalculator`: optional center + uniform scale-to-fit.  
- `BoundsChecker`: Cancel / ScaleToFit / Continue if geometry exceeds printable area.

---

## Gaps (known)

1. Mode 1 encoder not implemented (intentional — Mode 2 only).  
2. `ESC.` device-control not wired into live TX (handshake is host-side only).  
3. No `OI;` / `ESC.B` pacing / `ESC.K` abort on cancel.  
4. Native `CI`/`AA` unused on plot path (polyline approx).  
5. `!PG` page feed not emitted after plot.  
6. HP-GL ingest does not map full HP-GL/2 attribute set.

---

## Key source files

| Area | Path |
|------|------|
| Pipeline | `src/PNC1050.Spooler/PlotPipeline.cs` |
| HP-GL in | `src/PNC1050.AutodeskPlot/HpglParser.cs` |
| CAMM out | `src/PNC1050.CammGl3/CammGl3Encoder.cs` |
| Cmd docs | `src/PNC1050.CammGl3/CommandReference.cs` |
| ESC. | `src/PNC1050.CammGl3/DeviceControlProtocol.cs` |
| Serial | `src/PNC1050.Serial/*` |
| Pens | `src/PNC1050.Pens/*` |
| Paper | `src/PNC1050.Paper/*` |
| Constants | `src/PNC1050.Core/DeviceConstants.cs`, `Units.cs` |
