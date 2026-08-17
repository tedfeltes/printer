# Field Printer

A design dossier and reference software for a **portable, low‑energy, low‑consumable
printer** for construction stakeout and small plan output — the kind of print job
today performed by a total‑station data collector paired with a portable
POS printer or an office thermal plotter.

The design is grounded in the reference material shared in
`docs/02-reference-devices.md` (Casio HR / DR printing calculators, historical
handheld thermal calculators, a Monarch matrix‑printer patent, and a modern
POS thermal‑head data sheet). The goal is not to reinvent the printer engine,
but to combine one of these well‑proven mechanisms with a modern low‑power
MCU + BLE link and a data pipeline that speaks the file formats a surveyor or
foreman already has (LandXML, CSV points, DXF alignments).

## Two build paths

The dossier deliberately keeps two implementation paths open, because the
right one depends on how much graphics you truly need and how important
archival ink is:

| Path | Engine | Consumables | Graphics | Best for |
|------|--------|-------------|----------|----------|
| **A. Retrofit** ([docs/05](docs/05-retrofit-hr200rc.md)) | Casio HR‑200RC drum + hammer, unchanged | Plain 58 mm paper + IR‑40 ink roller | Text only (12 col × N rows) | Stake tags & cut/fill reports where archival ink matters |
| **B. Clean‑sheet** ([docs/06](docs/06-cleansheet-thermal.md)) | Fujitsu FTP‑628MCL / SII LTPA245 class 58 mm thermal line head | 58 mm thermal paper roll | 384 dots × arbitrary length monochrome bitmap | Stakeout reports + small strip‑plots of the alignment / cross‑section |

Both paths share the same battery envelope, enclosure family, firmware
architecture, and software toolchain. See `docs/04-architecture.md`.

## Layout

```
docs/                    Design dossier (start with 00-overview.md)
src/pyfieldprint/        Python package: parse LandXML/CSV/DXF, render to a
                         58 mm monochrome bitmap or an impact-column text
                         report; drive a serial thermal head over ESC/POS
firmware/reference-mcu/  Reference MCU firmware skeleton (thermal line head)
hardware/                Schematic and mechanical placeholders
samples/                 Small stakeout / alignment example files
tests/                   Pytest suite for the rendering pipeline
```

## Quick start (software side)

```bash
cd src/pyfieldprint
python -m pip install -e '.[dev]'
pyfieldprint report --format=impact  samples/points.csv        preview.txt
pyfieldprint report --format=thermal samples/points.csv        preview.png
pyfieldprint plot   --width-mm=48    samples/alignment.dxf     alignment.png
```

Everything renders to files first (`.txt` / `.png`); the MCU/serial send
step is a separate command so the reviewer can eyeball every job before
paper is consumed.

## Status

This is a design‑stage repository. Docs and Python tooling are
implemented and testable today; the reference firmware is a
skeleton that names the right registers/timings for the target
thermal head but marks datasheet‑specific values as TODOs. See
`docs/12-roadmap-and-open-questions.md` for what's next.
