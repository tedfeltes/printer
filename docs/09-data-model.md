# 09 — Data model

The device deliberately does not "author" survey data. It accepts
three input forms — all industry standard — and turns them into
paper.

## Input 1: CSV point list

The simplest field format. Every row is one stake:

```
PntID,N,E,Z,Desc
101,4783102.412,586214.771,132.442,"CP1"
102,4783115.008,586220.335,132.198,"BLDG-NE"
103,4783129.774,586221.559,132.041,"BLDG-SE"
...
```

Optional trailing columns:

- `Sta` and `Off` — station along a reference alignment and signed
  offset. If present, printed on the report; if not, computed from
  the alignment (input 3) or omitted.
- `CutFill` — signed elevation change vs. design surface.
- `Group` — arbitrary tag used to sort / page‑break.

Column headers are case‑insensitive; the first two are
`PntID + N/E` or `PntID + Northing/Easting`. See
`src/pyfieldprint/pyfieldprint/stakeout.py`.

## Input 2: LandXML `<CgPoints>` / `<Alignment>`

Standard LandXML 1.2. We parse:

- `<CgPoints>` → same schema as the CSV input.
- `<Alignment>` → a station→(N,E) function for computing station +
  offset if the CSV omits them; also drives the strip plot's paper
  axis when the user picks "station forward" orientation.
- `<Profile>` → the design elevation used to compute CutFill.

Anything outside those three tags is ignored (we don't need
`<Surface>` for this print job; strip plots plot linework, not
TINs).

## Input 3: DXF subset

Autodesk R12 ASCII DXF, sufficient for what a construction plan
strip‑plot needs:

| Entity | Handled | Notes |
|--------|:-------:|-------|
| `LINE`         | ✓ | 2‑point |
| `LWPOLYLINE`   | ✓ | closed & open |
| `POLYLINE`+`VERTEX` | ✓ | legacy |
| `POINT`        | ✓ | small `+` mark |
| `TEXT`         | ✓ | Hershey Simplex, size clamped to head resolution |
| `MTEXT`        | ✓ | plain text only, no rich formatting |
| `CIRCLE` / `ARC` | ✓ | rasterised into short chord segments |
| `HATCH`        | — | ignored (add later) |
| `INSERT` (blocks) | ✓ | expanded in place |
| `LAYER`        | ✓ | on/off, colour ignored (mono print) |
| `SPLINE`       | ✓ | polyline‑approximated |
| `DIMENSION`    | — | ignored |

Coordinates are treated as N/E in the same CRS as the CSV/LandXML
input. Units are read from the DXF `$INSUNITS` header var.

## Output 1: Stakeout report

Rendered in `pyfieldprint.report`. Two backends:

- **Impact** (retrofit variant): fixed 24‑column monospace text,
  drum‑glyph set only. Header block + one row per point + optional
  "total lines: N" footer. Every job ends with 3 blank feed lines
  for the tear‑off perforation.
- **Thermal** (clean‑sheet variant): 384‑dot wide monochrome bitmap.
  Header includes project name, date/time, operator initials, job
  number; body columns are ID / N / E / Z / Sta / Off / CutFill /
  Desc, sized to fit; page break every 20 rows.

Example impact output (24 columns, hand‑rolled to hit the drum's
glyph subset):

```
FIELD PRINTER  J#00147
PROJ  RTE7-STA10-STA25
DATE  2026-08-17 14:22
OP    TF

PID   STA    OFF  CUT/FIL
101 12+50.0  0.0  +0.12
102 12+63.5  8.5R -0.44
103 12+80.0  8.5R -0.51
104 13+00.0  0.0  +0.00
...
14 STAKES   END
```

Example thermal output is a 384‑wide, ~500‑high PNG rendered from
the same data, with box rules between columns.

## Output 2: Stake tag

One tag per print (`GS ( X 01`):

```
   PT 47
   STA 14+22.50
   OFF 5.00 R
   CUT 0.42
   RTE7  JOB147
```

Rendered ~200 dots wide × 240 dots tall at 8 dots/mm (25 × 30 mm).
Auto‑cut follows.

## Output 3: Strip plot

384 dots wide × N dots tall monochrome. Rendered by
`pyfieldprint.stripplot` from the DXF subset. Layout:

```
┌─────────────────────────────────┐  ← header band: scale bar, north,
│  1"=20'   N↑    JOB147          │      project, job, date, station range
│  STA 12+50 ─ 13+50              │
├─────────────────────────────────┤
│                                 │
│                                 │
│           (linework)            │  ← plot band, station-forward
│                                 │      or north-up, user choice
│                                 │
│                                 │
├─────────────────────────────────┤
│    ── tick every 10' ──          │  ← footer band: station tics
│    STA 13+50                    │
└─────────────────────────────────┘
```

The paper is the Y axis; the X extent is capped at 48 mm print
width. Long alignments print as consecutive strip‑plot pages
(paper cut between pages if the cutter is fitted).

## Job envelope

Every job carries a lightweight header the firmware stores in
flash for the F‑7 audit trail:

```json
{
  "job_id": 147,
  "created_utc": "2026-08-17T14:22:03Z",
  "project": "RTE7-STA10-STA25",
  "operator": "TF",
  "device": "field-printer-v1",
  "firmware": "0.3.0",
  "input_hash": "sha256:abc123...",
  "printed_bytes": 6144
}
```

`input_hash` is the SHA‑256 of the raw input file, so a later audit
can prove which CSV / LandXML / DXF version was on paper.
