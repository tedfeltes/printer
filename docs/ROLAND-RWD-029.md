# Roland RWD-029 (official CAMM-1 driver package)

Reference material from the **official Roland CAMM-1 DRIVER for Windows XP/2000/NT 4.0** package (RWD-029), used only as a vendor specification check against this proprietary PNC-1050 plot path.

Text files checked into `assets/roland-rwd-029/`:

| File | Role |
|------|------|
| `README.TXT` | Install notes, vector-only behavior, serial flow-control policy, RO-0 |
| `RDGCAMM1.INF` | Model list + serial port string `,9600,N,8,1,H` |
| `RDGCAMM1.DCF` | Driver configuration companion |
| `PNC1050.RPD` | PPD-style device description for **PNC-1050** |

Binaries (`Setup.exe`, PE sections) are **not** reverse-engineered and are not part of this repository.

## Facts confirmed for PNC-1050

| Topic | RWD-029 value | Our code |
|-------|---------------|----------|
| Model | `PNC-1050`, `ModelType: CAMM1G` | `DeviceConstants.ModelName` / `ModelType` |
| Serial | `Port = ,9600,N,8,1,H` (Hardware) | Default 9600 8-N-1 Hardware |
| Xon/Xoff | Not supported for RS-232C CAMM-1 class (README) | `XOnXOffSupported = false` |
| Resolution | `*DefaultResolution: 1016dpi` | 0.025 mm/step (40 units/mm) |
| Default page | `335.0×1600.0` mm | Paper catalog `335x1600` |
| HW margins | `0 0 0 0` | Zero margins on Roland default size |
| Max width | ~335 mm (custom width param capped in practice) | `MaxPlotWidthMm = 335` |
| Max length | User’s Manual / long-feed class | `MaxPlotLengthMm = 24998` |
| Machine rotate | Disable rotate; select **RO-0** | Documented in protocol / troubleshooting |
| Content | Vectors only; no fill/bitmap; outline TrueType | HP-GL/2 → CAMM-GL III vector pipeline |

## How this project differs

RWD-029 is a legacy Windows print driver for CAMM-1 cutting. This solution is a **new** Windows 11 vector plot path for Civil 3D / AutoCAD 2026 (plot-to-file → spooler → CAMM-GL III Mode 2 over USB→RS-232C). We reuse **published device numbers and policies** from RWD-029 text, not the old installer or GDI driver binary.

The PowerShell installer (`installer/setup.ini` + `Install-PNC1050.ps1`) mirrors the classic installer’s **operational** sequence: `[ROLAND]` model → `Port` / `TimeOut` / `CopyFiles` / `DataSection` → EnumPorts (COM/LPT/USB) → `SetDefaultCommConfig` for `,9600,N,8,1,H`.

