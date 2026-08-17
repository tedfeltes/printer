# 04 — System architecture

Two builds, shared architecture. This page is the shared skeleton;
[`docs/05`](05-retrofit-hr200rc.md) and [`docs/06`](06-cleansheet-thermal.md)
give the variant‑specific details.

## Block diagram (shared)

```
                                                      ┌───────────────────┐
   ┌──────────────┐         BLE (NUS) / USB-CDC       │ MCU               │
   │ Phone / Data │  ◀──────────────────────────────▶ │  nRF52840  or     │
   │  Collector   │        ESC/POS bytestream         │  RP2040 + BLE mod │
   └──────────────┘                                   │                   │
        stakeout                                      │  ┌─────────────┐  │
        CSV/DXF/                                      │  │ Job queue   │  │
        LandXML                                       │  │ + rasterizer│  │
                                                      │  └─────────────┘  │
                                                      │        │          │
                                    Preview to OLED   │        ▼          │
                                    128×64 mono ────  │  Print scheduler  │
                                                      │        │          │
                                                      └────────┼──────────┘
                                                               │
                                        Head bus (variant-specific)
                                                               │
      ┌─────────────────────┐         ┌───────────┴───────────┐
      │  Retrofit variant   │         │  Clean-sheet variant  │
      │                     │         │                       │
      │  Casio HR-200RC     │         │  58 mm thermal head   │
      │  mechanism:         │         │  (Fujitsu FTP-628 /   │
      │    drum motor       │         │  SII LTPA245 /        │
      │    hammer bank      │         │  APS ELM205 class),   │
      │    paper stepper    │         │  paper stepper,       │
      │    P--Error sensor  │         │  head thermistor,     │
      │                     │         │  auto-cutter (opt.)   │
      └──────────┬──────────┘         └───────────┬───────────┘
                 │                                │
                 ▼                                ▼
        Casio-style feed motor            NEMA-8 or 20 mm stepper
        + hammer solenoid driver          + head strobe driver
        (existing motor driver IC)        (7 or 8 strobe FETs)

   Power tree:  USB-C 5 V ──▶ TP4056 charger ──▶ 3.7 V Li-ion 2000 mAh
                                                     │
                                                     ├── 3.3 V LDO ──▶ MCU/BLE/OLED
                                                     └── boost/direct ─▶ head driver
```

## Layers

- **L0 Mechanism** — the print engine and its immediate motors/solenoids.
  Variant‑specific.
- **L1 Head driver** — the electronics that turn logic‑level commands
  into the currents/pulses the mechanism needs. Variant‑specific,
  but with a single common API up to L2.
- **L2 Rasterizer / job scheduler** — takes a job (bitmap or text
  columns), slices it into head‑sized bands, applies thermal
  history compensation (thermal variant only) or hammer scheduling
  (impact variant only), sequences paper feed steps in between, and
  reports back progress. Common to both variants.
- **L3 Print API** — ESC/POS‑like command stream. Any host that
  already speaks to a POS thermal printer works. Adds a few custom
  extensions for `STAKE_TAG`, `STRIP_PLOT_HEADER`, and `CUT`.
- **L4 Host bridge** — BLE NUS + USB‑CDC ACM.
- **L5 Host app** — phone, tablet, or field data collector. Runs the
  `pyfieldprint` pipeline (or its native equivalent) to convert
  LandXML / CSV / DXF into ESC/POS. See `src/pyfieldprint/`.

The clean separation between L2 and L5 is deliberate: the same host
software drives either variant, and the same MCU code drives either
variant with the L1 driver swapped out.

## MCU choice

**Baseline: Nordic nRF52840.**

- Integrated BLE 5.0 LE, so no radio companion chip; simpler CE/FCC.
- 1 MB flash / 256 KB SRAM. Plenty for the rasterizer (worst‑case
  ~9 KB per band at 384×192 mono) and a ~4 MB job queue if we add a
  SPI NOR flash chip.
- USB‑CDC on the built‑in USB peripheral.
- 3 × EasyDMA channels — enough to strobe the thermal head via SPI
  while the paper stepper runs on a PWM timer.
- Sleeps to ~1.5 µA in System OFF; ~2.5 µA holding a BLE connection
  at 1 s interval. See [`docs/08`](08-power-budget.md).

Alternative: RP2040 + external nRF52 or BLE‑capable module. Better
Python‑on‑device story; needs an extra part; a bit more current in
idle. Consider only if we want to run MicroPython on the device.

## Rasterization strategy

The thermal line head sees the world as **rows of 384 dots**. The
rasterizer runs at the MCU:

- **Text** — the report renderer in `pyfieldprint.report` produces a
  1‑bit PGM already conforming to 384 dots wide. The MCU just reads
  it row‑by‑row and clocks it into the head shift register.
- **Strip plot** — the same PGM strategy, but rendered by
  `pyfieldprint.stripplot` from a DXF subset. Long jobs are streamed
  from the host as they render; the MCU never needs to buffer more
  than ~1 s of paper (≈ 60 rows) at a time.
- **Impact variant** — text only. The MCU walks a `char[24]` line
  buffer and drives the drum + hammer bank the same way the Casio
  logic does; there is no 2‑D bitmap.

## Failure & safety

- Print head thermistor is sampled every 100 ms; if the head exceeds
  70 °C we suspend the job with a "cool‑down" banner on the OLED.
- Paper‑out is detected by the standard photointerrupter present on
  every head we're considering; the job pauses and resumes after a
  fresh roll snap‑in.
- P‑‑Error style paper jam recovery from the Casio DR‑200R (v key
  or RESET) is imitated: `PRINT` + `FEED` held together for 2 s
  cancels the current job.
- All jobs are checkpointed to SPI flash so a battery pull can be
  followed by a "resume?" prompt on power‑up.

## What each variant page adds

- [`docs/05-retrofit-hr200rc.md`](05-retrofit-hr200rc.md): the exact
  disassembly, PCB replacement, motor / hammer signal mapping, and
  enclosure changes to turn an HR‑200RC into build A.
- [`docs/06-cleansheet-thermal.md`](06-cleansheet-thermal.md): the
  clean‑sheet PCB, head module choice, head interface signals, and
  enclosure for build B.
