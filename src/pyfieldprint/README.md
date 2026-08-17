# pyfieldprint

Reference software pipeline for the field-printer design in
[`../../docs/`](../../docs/). Parses CSV / LandXML / DXF stakeout data
and produces one of:

- `report` — a stakeout report, either as a **24-column text page** for the
  impact (Casio HR-200RC retrofit) variant or a **384-dot-wide PNG bitmap**
  for the thermal variant.
- `tag` — a **stake tag** for one point: point ID and station/offset in a
  large font, ready to staple to a stake.
- `plot` — a **strip plot** of a DXF alignment or plan snippet, 384 dots
  wide by however tall the drawing needs.

Every subcommand writes to a file (`.txt` or `.png`) or emits an ESC/POS
bytestream that any 58 mm POS thermal printer will accept — so the same
tool is used to preview a job on a phone and to actually drive the field
device.

## Install

```bash
python -m pip install -e '.[dev]'
```

## Try it

```bash
# Stakeout report — impact 24-column text
pyfieldprint report --format impact ../../samples/points.csv preview.txt
cat preview.txt

# Stakeout report — thermal 384-dot bitmap
pyfieldprint report --format thermal ../../samples/points.csv preview.png

# Stake tag for one point
pyfieldprint tag --point 102 ../../samples/points.csv tag.png

# Strip plot of an alignment
pyfieldprint plot ../../samples/alignment.dxf plot.png

# ESC/POS bytes ready for a serial thermal printer
pyfieldprint report --format thermal --escpos ../../samples/points.csv report.escpos
# then: cat report.escpos > /dev/ttyUSB0
```

Run the test suite:

```bash
pytest -q
```
