# 06 — Variant B: clean‑sheet 58 mm thermal

## Print engine

We choose from the family of **58 mm integrated thermal print
mechanisms** widely used in POS printers, credit‑card terminals, and
handheld receipt printers. Three specific parts, chosen because their
datasheets are in the shared Drive folder and their specs are
verified:

| Vendor | Part | Print width | Dots | Density | Head supply | Battery‑direct? | Op temp | Notes |
|--------|------|-------------|------|---------|-------------|:---------------:|---------|-------|
| **Fujitsu** | **FTP‑623MCL400** (front) / FTP‑623MCL402 (rear) | 48 mm | 384 | 8 dots/mm (203 dpi) | 4.2 – 8.5 V | **Yes** (no boost) | +5…+40 °C | 57.5 mm/s, 75 g mech, 3.0 A peak head @ 7.2 V, 0.7 A avg motor, 5 V/0.15 A logic; ships with optional FTP‑623DCL002 interface board using FTP‑623CU001 MCU + FTP‑633GA101 gate array |
| Seiko Instruments | **LTP02‑245‑13** | 48 mm | 384 (H) × 16 dots/mm V | 8 dots/mm H | 5.5 – 9.5 V | No (boost required) | **−10…+50 °C** | 100 mm/s, 28 g mech, 2.64 A peak head @ 9.5 V, 0.60 A motor, 3.3 V/0.10 A logic; 0.03125 mm feed pitch; needs Vdd→Vp sequencing and 48‑step back‑feed at init |
| Fujitsu | FTP‑628MCL family (101/103/104) | 48 mm | 384 | 8 dots/mm | 7.2 V nominal | No (boost required) | +5…+40 °C | Newer‑envelope Fujitsu alternate; considered if FTP‑623 lead time is an issue |

**Baseline pick: Fujitsu FTP‑623MCL400** for the first prototype,
migrating to FTP‑623MCL402 (rear paper) + partial cutter for the
production stake‑tag SKU. This choice is driven by the direct
battery drive: 4.2 – 8.5 V straight to the head means we can
**delete the 7.4 V head‑rail boost converter** from the BOM in
[`docs/10-bom.md`](10-bom.md), one fewer part, one fewer point of
failure, better efficiency at the head, and simpler layout.

The **Seiko LTP02‑245‑13** is the alternate we pick when
winter‑construction operation matters more than BOM cost. Its
−10 °C low end covers most temperate‑climate jobs; the FTP‑623's
+5 °C guaranteed lower limit does not.

## Head interface (values from the datasheets in the shared folder)

The clean‑sheet driver needs to produce:

- **Serial data + clock** into the head shift register: shift 384 bits
  (48 bytes) per printed row. At 4 MHz SPI clock this is 96 µs / row,
  well under the ~2.5 ms strobe window.
- **Latch (/LAT)**: pulse to transfer the shifted row into the head
  latch. Both FTP‑623 and LTP02 use CMOS logic for CLK, /LAT, DI,
  and DST — connect them straight to a 3.3 V MCU.
- **Strobe (STB / DST)**: gated enables. LTP02 activates up to 45
  dots simultaneously and thus splits the 384 dots into ~9 groups;
  FTP‑623 uses fewer groups. In both cases only one strobe group is
  active at a time to keep peak current inside the head's per‑group
  budget.
- **Head power (Vp / Vh)**:
  - **FTP‑623MCL400**: 4.2 – 8.5 V direct from the battery. A
    high‑side P‑FET gates the rail when idle; **no boost regulator**.
  - **LTP02‑245‑13**: 5.5 – 9.5 V. Requires a TPS61030‑class boost
    from the 3.7 V Li‑ion cell, and **strict power sequencing**:
    Vdd (3.3 V) up first, then Vp; reverse on shutdown. Per the
    datasheet, keep Vp off while not printing to prevent
    electrolytic corrosion of the thermal head.
- **Thermistor**: analog input; both heads expose one on the FPC.
  Used to derate dot energy via the thermal‑history model in
  [`docs/07-firmware.md`](07-firmware.md).
- **Paper stepper**: 4‑wire bipolar; driven by a DRV8837 or A4988
  class driver. LTP02 uses a 0.03125 mm feed pitch (32 microsteps/mm
  vertical); FTP‑623 is 0.125 mm (8 microsteps/mm). At L2 the
  scheduler abstracts this to "microsteps per row".
- **Paper‑out**: photointerrupter, digital input with a weak pull‑up.
  On LTP02 the datasheet warns the sensor may glitch — debounce it.

Datasheet‑critical numbers that **must be re‑checked before
committing timing constants** to silicon (the firmware skeleton
marks them all as `TODO(printhead-tune)`):

- Per‑group strobe base pulse width at nominal Vp and 25 °C.
- Per‑pixel activation energy `E0` (mJ).
- Thermistor B‑value and beta‑table for the head's on‑FPC NTC.
- Minimum pause between activations of the same heat element
  (LTP02 datasheet: ≥ 0.5 ms).
- Back‑feed inhibition (LTP02: feed ≥ 48 steps at init, after
  set/release, after backfeed, after cut).

## PCB block

```
                    ┌──────────────────────────────────────────┐
                    │ nRF52840 QIAA                            │
   USB-C ───┬──▶ TP4056 ─▶ 3.7 V cell (2000 mAh Li-ion)        │
            │              │                                    │
            │              ├─▶ TPS61030 boost → 7.4 V, 2 A ────▶│ head Vhead
            │              │                                    │
            │              └─▶ TLV758P 3.3 V LDO ──────────────▶│ MCU / OLED / radio
            │                                                    │
            └────▶ ESD + CC config for USB-CDC ─────────────────▶│ MCU USB
                                                                 │
                    Head bus: SPI + LAT + 7×STB + THERM(ADC) + PAPER_OUT ─▶ thermal head
                    Stepper bus: DRV8837 STEP/DIR ─▶ paper motor
                    Aux: OLED SSD1306 I²C; 3 tact switches; LED
                    Flash: W25Q32 (4 MB) for firmware + jobs
                    Backup: 47 mF supercap on VDD for last-gasp save
                    Antenna: on-PCB inverted-F for BLE
                    └──────────────────────────────────────────┘
```

Full BOM in [`docs/10-bom.md`](10-bom.md).

## Enclosure

- Wall thickness 2 mm ABS/PC blend, TPU overmould at the corners
  (IP54 gasket at the seam, IPx4 vent behind the paper exit).
- Two shells: **top** carries the print head + paper exit + OLED +
  buttons + USB port; **bottom** is the paper‑roll bucket + battery
  bay + PCB tray, with a spring‑loaded platen door that snaps up
  for roll change.
- Envelope target: **170 × 90 × 45 mm**, 320 g including a fresh
  roll (compares favourably with the 670 g HR‑200RC because we drop
  the calculator keypad and the drum + hammer bank).
- Belt clip loop / lanyard slots at the top.

## Consumables

- **Paper**: 58 mm × 30 m thermal roll (~2 000 stakeout report
  lines, or ~250 m of strip plot at 100 mm per plot). Any BPA‑free
  thermal receipt paper works; preferred is phenol‑free (Koehler
  Blue4est or Ricoh 130LM) so the roll can live in the same pocket
  as food and the crew's hands.
- **Cover / label mode** (optional): matte polypropylene label
  stock in 58 mm × 20 m for outdoor stake tags that must survive
  months of weather; requires the FTP‑628MCL103 with cutter.
- **No ink, no ribbon, no toner.**

## What the clean‑sheet variant gains

- **Graphics**: 384 dots × arbitrary length monochrome bitmap.
  Enough for readable strip plots at 1"=10' through 1"=50',
  scale bars, north arrows, QR codes linking back to the design
  file on the office server, and small isometric detail crops.
- **Single consumable**. Field crews carry a spare paper roll,
  full stop.
- **Faster line rate** — a 384‑dot thermal head runs 30 – 90 mm/s
  depending on temperature; that's ~2–5× the HR‑200RC's 1.6 LPS
  for text.
- **Longer field days per battery**, because there is no hammer
  banging on every column.

## What it loses vs. the retrofit

- **Archival grade**. Thermal paper fades over months of UV. Fine
  for a stake tag you'll pull tomorrow; bad for one you'll leave
  for a season. If you need the latter, print the same job on the
  variant‑A device or move to the (heavier) label stock.
- **Certification effort**. Everything on the PCB is new — the
  radio, the head driver, the USB stack — so we have to run a full
  FCC 15B + 15C sweep. The retrofit variant only certifies the
  radio.

## Development order for this variant

1. Buy an **FTP‑623MCL400 mechanism + FTP‑623DCL002 interface
   board** and a spool of FTP‑020PG021 paper. First bring‑up talks
   to the FTP‑623DCL002 over its Centronics or bus interface; the
   nRF52840 just parses ESC/POS from BLE and pushes formatted
   text/graphics to the Fujitsu board (Path 2a in
   [`docs/13`](13-how-to-use-this-repo.md)).
2. Once the whole pipeline (phone → BLE → nRF52840 → FTP‑623DCL002
   → paper) prints a stakeout report from `samples/points.csv`,
   design PCB v1 that drops the FTP‑623DCL002 and drives the
   FTP‑623 head directly with our own strobe firmware (Path 2b).
3. Bring the direct‑drive firmware up on the bench:
   - Print a 384‑dot black bar for 20 mm — confirms strobe timing
     is inside the head's SOA.
   - Print every 8th row for 100 mm — confirms feed alignment.
   - Print a Hershey‑font "HELLO" — confirms the raster path.
4. Design PCB v1's second revision (production shape + on‑PCB
   antenna). Add the FTP‑623MCL402 rear‑paper + cutter option for
   the stake‑tag SKU.
5. Print, test, certify (FCC 15B + 15C, CE RED / EN 55032 Class B).
