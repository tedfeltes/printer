# 13 — How to actually use this repo

If you just want to know "what device does this work with, and what am
I supposed to do with the code," this is the page. Everything else in
`docs/` is design detail behind these answers.

## TL;DR

There are **four ways to end up with a working field printer**,
listed cheapest / fastest first. All four use the same Python
pipeline in `src/pyfieldprint/`. Only path 3 uses the firmware
skeleton in `firmware/reference-mcu/`.

| Path | You buy | What it becomes | Cost / unit | Effort |
|:----:|---------|-----------------|:-----------:|--------|
| **0** | Any off‑the‑shelf **58 mm Bluetooth POS thermal printer** (~$25–40 on Amazon: MUNBYN ITPP047, Rongta RPP02N, Phomemo M110‑58, Zjiang ZJ‑5805 etc.) | A field printer today, no custom hardware. Runs `pyfieldprint` on a phone or laptop → BLE → printer → paper. | $25–40 | 1 h |
| **1** | Casio **HR‑200RC** printing calculator + a small PCB retrofit kit | Archival‑ink field printer (drum + hammer + IR‑40 roller on plain paper). Text only. | ~$90 | Weeks (PCB + case work) |
| **2** | Fujitsu **FTP‑623MCL400** thermal head + **FTP‑623DCL002** interface board + Li‑ion + nRF52840 + case | Clean‑sheet portable thermal printer with graphics. **This is what the design in docs/06 targets.** | ~$120 | Weeks (PCB + firmware bring‑up) |
| **3** | Star Micronics **MP411MB‑24A** dot‑matrix mechanism + **BD500** board + 24 V supply + case | Clean‑sheet portable dot‑matrix printer: plain paper + ribbon, graphics + archival ink. | ~$180 | Weeks (PCB + firmware bring‑up) |

> Concrete recommendation for you: **do path 0 today** (validate the
> whole stakeout data pipeline on a $30 printer this weekend), and
> **plan path 2 in parallel** if you want a custom device with the
> exact envelope in [`docs/11-mechanical.md`](11-mechanical.md).

## The one‑paragraph explanation of what each file does

- **`src/pyfieldprint/`** — a Python package. Takes your survey
  data (CSV point list, LandXML `<CgPoints>`, or DXF plan snippet)
  and produces a printable output: either a plain 24‑column text
  report (impact printer), a 384‑dot monochrome bitmap (thermal
  printer), or an **ESC/POS bytestream** that any commodity 58 mm
  POS thermal printer will accept. Runs on your laptop or phone.
  **You use this on all four paths.**
- **`firmware/reference-mcu/`** — C source code intended for the
  microcontroller inside a **custom PCB** on path 2 or path 3.
  Contains the ESC/POS parser and the low‑level "shift 384 dots
  into a thermal head, strobe, feed paper" driver. **You do not
  touch this on paths 0 or 1.**
- **`docs/00`…`docs/12`** — the design dossier that explains why
  the parts, the layout, and the power budget are chosen the way
  they are. Reference material for whoever assembles the device
  (or you, if you're doing it yourself).

## Path 0 — Get a stakeout report on paper this weekend

**Buy** one of the following (all are ESC/POS compatible, 58 mm paper):

- MUNBYN ITPP047 — Bluetooth + USB, Amazon, ~$40 in the US
- Phomemo M110‑58 (or M08F) — Bluetooth, ~$35
- Rongta RPP02N — BLE + Wi‑Fi, ~$35
- Zjiang ZJ‑5805 / GOOJPRT PT‑210 — cheapest at ~$25

Any of these are 58 mm‑paper, ESC/POS printers, exactly the class
the field printer emulates.

**Install** the Python tool:

```bash
git clone https://github.com/tedfeltes/printer.git field-printer
cd field-printer
python -m pip install -e 'src/pyfieldprint[dev]'
pytest -q                       # 20/20 tests should pass
```

**Preview** a job before printing:

```bash
pyfieldprint report --format thermal \
                    --project 'RTE7-STA10-STA25' --operator TF --job-id 1 \
                    samples/points.csv preview.png
open preview.png                # macOS; use xdg-open on Linux
```

You should see a 384‑dot bitmap of the stakeout report.

**Print** on the physical printer. Two ways:

- **Over Bluetooth** (Linux with the printer paired as `/dev/rfcomm0`):

  ```bash
  pyfieldprint report --format thermal --escpos \
                      samples/points.csv /dev/rfcomm0
  ```

- **Save an ESC/POS file** and send it however you want (USB, BLE, an
  Android app like *ESC POS Printer* by *loyalty apps*):

  ```bash
  pyfieldprint report --format thermal --escpos \
                      samples/points.csv report.escpos
  # then: cat report.escpos > /dev/ttyUSB0
  # or transfer report.escpos to phone and use any ESC/POS sender app
  ```

That's it. You now have a working field printer for stakeout reports,
stake tags, and small strip plots. Every subsequent path just
replaces the hardware behind the ESC/POS bytestream.

## Path 1 — Retrofit a Casio HR‑200RC (archival ink SKU)

**When to do this** — the customer needs pigment ink on plain paper
(so the print survives being stapled to a stake in the sun for
months). No graphics. Text only.

**What you buy**

- 1 × Casio **HR‑200RC** (or HR‑170RC) printing calculator, $50
- Custom PCB (KiCad sources land in `hardware/schematic/` at
  milestone M3 — see [`docs/12`](12-roadmap-and-open-questions.md))
  populated with the BOM in [`docs/10-bom.md`](10-bom.md) Table 1:
  Nordic nRF52840, TLV758P LDO, TP4056 charger, DRV8837 stepper
  driver, MC33879 hammer driver, SSD1306 OLED, USB‑C jack, 3 tact
  switches, W25Q32 flash
- A moulded plastic keypad plate (STEP files land in
  `hardware/mechanical/hr200rc-keypad-plate/` at M4)
- 4 × AA cells or a 4 × AA‑sized Li‑ion charge pack

**Physical build**

1. Open the HR‑200RC (2 screws in the battery bay + 4 hidden under
   rubber pads on the underside).
2. Unclip the calculator PCB from the mechanism ribbon connector.
3. Verify the mechanism connector pinout against a scope while
   pressing keys on the original PCB — this is **Q1 in
   [`docs/12`](12-roadmap-and-open-questions.md)**. Update the
   pin table in [`docs/05`](05-retrofit-hr200rc.md) if reality
   differs from the placeholder.
4. Plug the new PCB into the mechanism ribbon.
5. Snap the new keypad plate over the top shell.
6. Reassemble.

**Firmware bring‑up**

Only `firmware/reference-mcu/printhead_hr200rc.c` matters on this
path. Everything else (`printhead_ftp628.c`, etc.) is unused. Steps:

1. In a Zephyr project, add `firmware/reference-mcu/` as an
   out‑of‑tree module.
2. Set the pin mappings in a `boards/` overlay for the retrofit PCB.
3. Fill in the HAL stubs at the top of `printhead_hr200rc.c`
   (`gpio_drum_step`, `gpio_drum_home_asserted`,
   `gpio_hammer_strike`, `stepper_paper_step`,
   `gpio_paper_out_asserted`) with Zephyr `gpio_pin_set_dt()` /
   `gpio_pin_get_dt()` calls.
4. Verify `HR200_DRUM_GLYPHS` matches the actual physical drum by
   running through characters '0'…'9' and reading the paper.

**How the Python side is used on this path**

The phone / tablet / office workstation runs `pyfieldprint report
--format impact` (the 24‑column text backend) and sends the resulting
text to the device over BLE. The firmware calls `printhead_text_line`
for each line — the drum + hammer engine prints it on plain paper
through the ink roller.

## Path 2 — Clean‑sheet portable thermal (the primary design)

**When to do this** — you want the full graphics‑capable field
printer described in the design dossier. Strip plots of alignments,
QR codes on stake tags, the works.

**What you buy** (all in [`docs/10-bom.md`](10-bom.md) Table 2)

- 1 × **Fujitsu FTP‑623MCL400** print mechanism, ~$45
  (rear‑paper variant is FTP‑623MCL402; both are 58 mm, 384 dots
  at 8 dots/mm, 57.5 mm/s, drivable directly from a 4.2–8.5 V
  battery pack with no boost regulator)
- 1 × **Fujitsu FTP‑623DCL002** interface board, ~$25 (contains
  the Fujitsu FTP‑623CU001 MCU + FTP‑633GA101 gate array — see
  the datasheet block diagram; you can either use this board *as
  the driver* or design your own around the nRF52840 as documented
  in [`docs/06`](06-cleansheet-thermal.md))
- Custom PCB with the rest of the BOM (nRF52840, TP4056, LDO,
  stepper driver, USB‑C, OLED, switches, flash)
- 1 × 3.7 V Li‑ion cell, 2000 mAh, protected
- 2 × injection‑moulded shells (STEP files at M4)
- 58 mm thermal paper rolls (any BPA‑free brand; prefer phenol‑free
  Koehler Blue4est)

**Two sub‑options for the print‑engine control**

- **2a. Fujitsu reference driver.** Use the FTP‑623DCL002 board
  as‑is; talk to it over its Centronics or bus interface (see the
  datasheet). Then your nRF52840 doesn't drive the head at all —
  it just parses ESC/POS and pushes formatted text/graphics to
  the Fujitsu board. **Fastest path to a working prototype.**
- **2b. Drive the head yourself.** Skip the FTP‑623DCL002 and
  build the head strobe electronics into your own PCB, using the
  nRF52840 + 7 FETs + stepper driver. Costs less (no Fujitsu
  interface board) and gives you full control over the
  thermal‑history compensation, but requires the driver firmware
  in `printhead_ftp628.c` — which is a starting scaffold, not a
  validated implementation. **Do this when you're ready to
  optimise.**

Start with 2a; migrate to 2b when the design is stable.

**Firmware bring‑up (option 2b path)**

1. In a Zephyr project, add `firmware/reference-mcu/` as an
   out‑of‑tree module.
2. Rename `printhead_ftp628.c` → `printhead_ftp623.c` in your
   build; the timing constants change between the two heads.
   Cross‑check `FTP628_STROBE_BASE_US`, the number of strobe
   groups, and the head thermistor B‑value against the
   `ftp-623mcl400_402.pdf` datasheet in the shared folder.
3. Fill in the HAL stubs (`spi_write_row`, `gpio_pulse_latch`,
   `gpio_strobe_group`, `gpio_head_power`, `stepper_step`,
   `adc_read_thermistor_c10`, `gpio_paper_out_asserted`) with
   Zephyr driver calls per your PCB pinmap.
4. Bring up head first on the bench: get a solid black bar out of
   the paper, then a test pattern of every 8th row, then a
   `HELLO`.
5. Wire in `escpos_parser.c` so BLE/USB byte streams from
   `pyfieldprint` drive real prints.

**How the Python side is used on this path**

Same as Path 0. The field crew's phone runs `pyfieldprint report`
or `pyfieldprint plot`, sends the ESC/POS bytestream over BLE, and
the device prints. From the phone's perspective the custom device
is indistinguishable from a MUNBYN receipt printer — that's the
whole point of speaking ESC/POS.

## Path 3 — Clean‑sheet dot‑matrix (plain paper + graphics + archival)

**When to do this** — you want variant B's graphics *and* variant
A's archival pigment ink at the same time. Willing to pay in size,
weight, and complexity for it.

**What you buy** (delta from Path 2)

- 1 × **Star Micronics MP411MB‑24A** mechanism, ~$100 (58/45 mm
  paper, 9‑pin, ribbon, ~5 LPS)
- 1 × **Star Micronics BD500 (BD500‑24)** control board, ~$40
- 1 × Star Micronics **RC100B** black ribbon cassette, $8
- 24 V DC supply — either a small boost converter from the Li‑ion
  cell (TPS61088 class) or a beefier 6 × NiMH pack driving the
  motor rail directly
- Same nRF52840 + USB‑C + OLED as Path 2

**How the Python side is used on this path**

Same as always: `pyfieldprint report | tag | plot` produces an
ESC/POS bytestream. The BD500 board speaks a superset of ESC/POS —
so the same `--escpos` output that drives the thermal head also
drives the MP400.

**How the firmware is used on this path**

If you're using the BD500 as your driver, you never touch
`firmware/reference-mcu/` — the BD500 is the "firmware". Your
nRF52840 just parses ESC/POS from BLE and forwards the appropriate
subset to the BD500 over UART.

If you want to drive the MP411 without the BD500 (much cheaper, much
harder), add a `printhead_mp411.c` to `firmware/reference-mcu/`
alongside `printhead_ftp628.c` and `printhead_hr200rc.c` — same L1
API, different HAL glue for the 9 hammer solenoid drivers and the
carriage motor. This is a future‑milestone task; not in the
skeleton today.

## Which files matter on which path — cheat sheet

| File / directory | Path 0 (off‑the‑shelf) | Path 1 (Casio retrofit) | Path 2 (FTP‑623 clean‑sheet) | Path 3 (MP400 clean‑sheet) |
|------------------|:----------------------:|:-----------------------:|:----------------------------:|:--------------------------:|
| `src/pyfieldprint/` — Python pipeline | ✅ core | ✅ core | ✅ core | ✅ core |
| `samples/` — CSV / LandXML / DXF demos | ✅ core | ✅ core | ✅ core | ✅ core |
| `docs/` — design dossier | reference | reference | required reading | required reading |
| `firmware/reference-mcu/printhead.h` | — | required | required | required |
| `firmware/reference-mcu/printhead_hr200rc.c` | — | ✅ core | — | — |
| `firmware/reference-mcu/printhead_ftp628.c` | — | — | ✅ core (rename to `_ftp623.c`; tune constants against `ftp-623mcl400_402.pdf`) | — |
| `firmware/reference-mcu/escpos_parser.[ch]` | — | required | required | required |
| `firmware/reference-mcu/protocol.md` | reference | reference | reference | reference |
| `hardware/schematic/` | — | required at M3 | required at M3 | required at M3 |
| `hardware/mechanical/` | — | required at M4 | required at M4 | required at M4 |

## Frequently asked

**Q: I don't want to build hardware. Is this repo useful to me?**
Yes — Path 0. The Python pipeline turns your stakeout data into a
form any $30 Bluetooth POS printer will print. That's the whole
"field printer" from the user's perspective; a custom device just
changes the plastic and the battery envelope.

**Q: Can I just use my office printer?**
Yes, for the report — `pyfieldprint report --format thermal
samples/points.csv report.png` produces a PNG you can print to
letter paper. The stake tag and strip‑plot outputs are shaped for
narrow rolls; they'll print fine but look small on letter paper.

**Q: I don't have a survey data file to test with. Now what?**
`samples/points.csv` and `samples/alignment.dxf` are already in the
repo. Run the CLI examples in the top‑level `README.md` against
them.

**Q: The firmware doesn't build.**
Correct — it's a scaffold, not a Zephyr project. It compiles
cleanly with `gcc -Wall -Wextra -Wpedantic -Werror -std=c99`
(there's a pytest test that verifies this) but building a
runnable image requires a Zephyr project you assemble around it
at M1 in [`docs/12`](12-roadmap-and-open-questions.md). This
was a deliberate choice — hard‑coding a Zephyr manifest here
would give the impression the firmware has been validated on
silicon, and it hasn't.

**Q: The BLE printer I bought speaks its own weird protocol, not
ESC/POS.** Some cheap printers (e.g. Phomemo M02 series) use a
proprietary protocol. Pick a model advertised as **"ESC/POS
compatible"** — the ones in the Path 0 list all are.

**Q: My paper doesn't cut automatically on Path 0.**
Most sub‑$40 receipt printers don't have an auto‑cutter. Tear the
paper off manually at the tear bar. On the custom builds (Path 2
and Path 3) you can spec an auto‑cutter variant (FTP‑623MCL402
+ cutter option, or the MP412 tear‑bar).

**Q: I want to make the printer decide what to print based on
sensors (level, GPS, etc.).** Add an application layer on top of
`pyfieldprint`. See the "job envelope" in [`docs/09`](09-data-model.md)
— the pipeline is already structured so you can build a job in
Python from any data source, not just a CSV file.
