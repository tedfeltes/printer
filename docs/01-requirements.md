# 01 — Requirements

Numbered so we can trace back to them from later docs.

## Functional

- **F‑1** Print a **stakeout report**: a table of
  `PointID · Northing · Easting · Elevation · Station · Offset · Description`
  in a fixed‑pitch font, at least 24 characters per line, ≥ 20 lines
  per sheet, tear‑off between sheets.
- **F‑2** Print a **stake tag**: single‑stake summary in a large font,
  1 stake per ~40 mm of paper, with the point ID as a big number that
  can be read at arm's length.
- **F‑3** Print a **strip plot** (clean‑sheet variant only): a
  north‑up (or station‑forward) monochrome raster plot of an
  alignment, cross‑section, or plan detail, drawn at a user‑chosen
  scale (1"=10' … 1"=200'), with a scale bar, a north arrow, and the
  station labels on the visible tics. Paper is the Y axis (long
  direction); the X extent is limited to the 48 mm print width.
- **F‑4** Accept input as:
  - LandXML `<CgPoints>` / `<Alignment>` / `<CrossSect>` blocks,
  - plain **CSV** points (`PntID, N, E, Z, Desc`),
  - a **DXF subset** (`LINE`, `LWPOLYLINE`, `POLYLINE`, `TEXT`, `POINT`).
- **F‑5** Preview every job to a screen (phone/tablet or the device's
  own e‑paper screen) *before* paper feeds. Cancel is always available.
- **F‑6** Reprint the last N jobs from device memory even after the
  source device (phone, data collector) has disconnected.
- **F‑7** Include a job header on every print with: project name, date,
  time, operator initials, and a monotonically increasing job number.

## Non‑functional

- **N‑1 Portability**: single‑hand carry, ≤ 400 g including battery
  and a fresh paper roll. Envelope ≤ 200 × 100 × 50 mm.
- **N‑2 Energy**: run a **full field day** of "printing whenever we
  want" from a single charge, defined as **≥ 300 stakeout lines +
  ≥ 30 strip plots of 100 mm length** with the device otherwise idle
  (BLE‑connected). Standby ≥ 30 days on a full battery. See the
  power budget in [`docs/08`](08-power-budget.md).
- **N‑3 Consumables**:
  - **Retrofit variant**: 1 × Casio IR‑40 (or generic) ink roller per
    ~9,000 lines; plain 58 mm × 30 m paper roll (~2,000 stakeout lines
    per roll).
  - **Clean‑sheet variant**: 1 × 58 mm × 30 m thermal paper roll
    (~1,500 stakeout lines or ~250 m of strip plot per roll). No ink.
  - Any consumable must be sourceable at any office‑supply / POS
    supply store worldwide (58 mm paper and IR‑40 rollers both are).
- **N‑4 Environment**: operate 0 °C to 50 °C (matches Casio HR spec of
  0–40 °C plus a margin for a hot cab). Storage –10 to 60 °C.
  Ingress IP54 (dust‑protected; splash from any direction). Survive a
  1.2 m drop onto plywood in the fresh‑roll orientation.
- **N‑5 Time to first line**: from BLE `PRINT` command to the first
  character on paper, ≤ 2 s from idle, ≤ 5 s from deep sleep.
- **N‑6 Legibility**: an operator with 6/6 vision must be able to
  read a stakeout report at arm's length under direct sunlight; a
  stake tag must be readable from ~2 m in a hi‑vis vest pocket.
- **N‑7 Field‑serviceable**: paper roll change ≤ 15 s without tools;
  ink‑roller / thermal‑head change ≤ 60 s with a coin as the only
  tool. All consumables snap or twist in; no screws.
- **N‑8 Regulatory**: FCC Part 15B / CE EN 55032 Class B; if BLE,
  FCC 15C / EU RED; RoHS; thermal paper BPA‑free (Phenol‑free
  Blue4est or equivalent) to keep it in tolerable range for a food‑
  handler crew.

## Interface

- **I‑1** BLE 5.0 LE, Nordic UART Service (NUS) profile; also
  advertised as a plain **serial‑over‑BLE** so any device‑collector
  vendor's "external printer" driver expecting ESC/POS works.
- **I‑2** USB‑C 2.0 as **USB‑CDC ACM** (same ESC/POS bytestream) for
  wired use and for firmware update. Charges the internal battery at
  ≤ 5 W (USB‑C BC 1.2, no PD needed).
- **I‑3** Physical: `PRINT`, `FEED`, `POWER`, and a 128×64 monochrome
  status OLED. That's the entire panel. (Complex configuration lives
  in the phone / tablet app.)

## Out of scope

- Cellular, LTE, Wi‑Fi. BLE + USB is enough for the field crew's
  phone/tablet or data collector.
- On‑device design authoring. This is a print device, not a CAD app.
- Color printing.
