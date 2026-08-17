# Field Printer

A design dossier and reference software for a **portable, low‑energy,
low‑consumable printer** for construction stakeout and small plan
output — the class of device that a Casio HR‑200RC printing
calculator, a Fujitsu FTP‑623 thermal head, or a Star MP411 dot
matrix mechanism would each be a natural core for.

## → Start here: [`docs/13-how-to-use-this-repo.md`](docs/13-how-to-use-this-repo.md)

That page answers, in order:

1. **What device does this work with?** (Four concrete options,
   with real part numbers.)
2. **What do I do with the Python files?** (Use them today with any
   off‑the‑shelf 58 mm Bluetooth POS printer — no custom hardware
   required.)
3. **What do I do with the firmware files?** (Nothing, until you're
   building a custom PCB on Path 2 or Path 3. They're a scaffold, not
   a shipping image.)
4. **Retrofit an existing device or build from scratch — how, step
   by step?** (One numbered walk‑through per path.)

## Four ways to end up with a working device

| Path | You buy | Cost | Effort | Best for |
|:----:|---------|:----:|:------:|----------|
| **0. Off‑the‑shelf** | Any $25–40 58 mm Bluetooth POS printer (MUNBYN, Phomemo, Rongta) | $30 | 1 h | Validate the whole design + data pipeline today |
| **1. HR‑200RC retrofit** | Casio HR‑200RC + custom PCB | ~$90 | weeks | Archival pigment ink on plain paper, text only |
| **2. FTP‑623 clean‑sheet** | Fujitsu FTP‑623MCL400 head + Li‑ion + custom PCB | ~$120 | weeks | **Primary design** — graphics‑capable, direct battery drive, no boost |
| **3. MP411 clean‑sheet** | Star MP411MB‑24A + BD500 + 24 V supply + case | ~$180 | weeks | Plain paper + ribbon + graphics + archival, at the cost of size/weight |

## Layout

```
docs/                    Design dossier (start at 13-how-to-use-this-repo.md,
                         then 00-overview.md for the design walk-through)
src/pyfieldprint/        Python package: parse LandXML/CSV/DXF, render to a
                         58 mm monochrome bitmap or an impact-column text
                         report; drive any ESC/POS printer over BLE/USB/file
firmware/reference-mcu/  Reference MCU firmware skeleton (only used on
                         Paths 2 and 3 when you're building a custom PCB)
hardware/                Schematic and mechanical placeholders (M3/M4)
samples/                 Small stakeout / alignment example files
tests/                   Pytest suite (20/20 passing)
```

## Quick start (Path 0 — works today, no custom hardware)

```bash
python -m pip install -e 'src/pyfieldprint[dev]'
pytest -q                                                    # 20/20

# Preview a stakeout report as a PNG (open with any image viewer):
pyfieldprint report --format thermal \
                    --project 'RTE7-STA10-STA25' --operator TF --job-id 1 \
                    samples/points.csv preview.png

# Or generate ESC/POS bytes and send them to a 58 mm Bluetooth POS
# printer paired at /dev/rfcomm0:
pyfieldprint report --format thermal --escpos \
                    samples/points.csv /dev/rfcomm0
```

See [`docs/13-how-to-use-this-repo.md`](docs/13-how-to-use-this-repo.md)
for the same three commands adapted to each of the four build paths.

## Status

- Design dossier: complete (`docs/00`…`docs/13`).
- Python pipeline: implemented, tested, runs today.
- Reference firmware: scaffold with a clean L1 driver API; every
  datasheet‑dependent value marked `TODO(printhead-tune)`; compiles
  cleanly under `gcc -Wall -Wextra -Wpedantic -Werror -std=c99`.
- Hardware (schematics + enclosures): planned for M3/M4 in
  [`docs/12-roadmap-and-open-questions.md`](docs/12-roadmap-and-open-questions.md).
