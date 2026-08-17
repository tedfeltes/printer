# 06 — Variant B: clean‑sheet 58 mm thermal

## Print engine

We choose from the family of **58 mm integrated thermal print
mechanisms** widely used in POS printers, credit‑card terminals, and
handheld receipt printers. All three of the vendors below sell
mechanisms that are electrically similar (7 – 8 strobe groups,
serial data in, one paper stepper, one head thermistor, one
photointerrupter, optional auto‑cutter):

| Vendor | Family | Print width | Dots | Density | Auto‑cutter | Notes |
|--------|--------|-------------|------|---------|-------------|-------|
| Fujitsu | FTP‑628MCL (101/103/104 variants) | 48 mm | 384 | 8 dots/mm (203 dpi) | Yes (guillotine) | Long‑standing POS incumbent, well‑documented app note |
| Seiko Instruments | LTPA245 series (LTPD245 with cutter) | 48 mm | 384 | 8 dots/mm | Yes | Very low mechanism weight, high line speed |
| APS | ELM205 / ELM207 | 48 mm | 384 | 8 dots/mm | Optional | Popular in European kiosks |

Baseline pick: **Fujitsu FTP‑628MCL101 without cutter** for the
first prototype, then **FTP‑628MCL103** with partial cutter for the
production stake‑tag SKU. All three vendors are functionally
interchangeable in the L1 driver.

## Head interface (typical, verify against chosen head's datasheet)

The clean‑sheet variant driver needs to produce:

- **Serial data + clock** into the head shift register: shift 384 bits
  (48 bytes) per printed row. At 4 MHz SPI clock this is 96 µs / row,
  well under the ~2.5 ms strobe window.
- **Latch (LAT)**: pulse to transfer the shifted row into the head
  latch.
- **Strobe (STB1..STB7)**: 7 gated enables. To keep peak current
  inside a 2 A budget from a 7.4 V rail, only one strobe group is
  active at a time, walking through the 7 groups per row.
- **Head power**: switched by a P‑FET high‑side switch so the head is
  only powered while a job is running.
- **Thermistor**: analog input; used to derive dot‑energy compensation.
- **Paper stepper**: 4‑wire bipolar; driven by a DRV8837 or A4988
  class driver. One row = one microstep for 8 dots/mm at 1/8
  microstepping; adjust so `paper mm = rows × 0.125 mm`.
- **Paper‑out photointerrupter**: digital input with weak pull‑up.

**Do not commit these timings to production silicon without
cross‑checking the specific head's datasheet.** Values like
strobe pulse width, minimum inter‑row time, and per‑dot energy vary
between the three vendors above by ±50 %. The firmware scaffold in
`firmware/reference-mcu/` names these values as configuration
constants precisely so they can be tuned per head.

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

1. Buy the Fujitsu FTP‑628MCL evaluation kit + a spool of paper.
2. Bring up the head off an nRF52840‑DK and a hand‑wired DRV8837 /
   boost board on the bench: print a 384‑dot black bar, then a
   test pattern of every 8th row, then a Hershey‑font "HELLO".
3. Wire in the ESC/POS parser in `firmware/reference-mcu/` and
   verify a paired iPhone + `pyfieldprint` can print a stakeout
   report from `samples/points.csv`.
4. Design PCB v1 (production shape + on‑PCB antenna).
5. Print, test, certify.
