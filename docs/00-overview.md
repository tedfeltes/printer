# 00 — Overview

## Problem

A construction crew in the field needs to convert survey / design data —
stakeout points, alignments, cross‑sections, cut/fill reports — into a
physical artifact they can hand to a laborer, staple to a stake, or file
into the daily log. Today this is typically done one of three ways, all
imperfect for a truck‑bed environment:

1. **Print in the office** and drive the paper out to the site. Slow; the
   moment the design changes the paper is stale.
2. **Show the phone/tablet screen** to the field crew. Unreadable in sun,
   dies with the battery, cannot be stapled to a stake, cannot be signed.
3. **Full‑size portable inkjet plotter** (e.g. HP OfficeJet 250 class).
   Bulky, thirsty for ink, hates dust and vibration, needs 8.5" × 11"
   paper handling.

## Goal

A **hand‑holdable, low‑energy, low‑consumable printer** that lives in
the same pocket / dashboard bin as a total station data collector or a
rugged phone, and outputs one of:

- A **stakeout report** — a short, columnar text sheet listing point IDs,
  Northing / Easting / Elevation, station+offset, and description, one
  row per stake, easy to tear off and hand out.
- A **stake tag** — one‑stake‑per‑strip label: `PT 47 · STA 14+22.50 ·
  OFF 5.00 R · CUT 0.42`, in large type, tearable at the perforation.
- A **strip plot** — a narrow scrolling raster plot of the local
  alignment, cross‑section, or plan detail, at scale ~1"=10' to 1"=50',
  printed on the same paper roll.

The reference devices in
[`docs/02-reference-devices.md`](02-reference-devices.md) — Casio HR /
DR printing calculators, TI's original thermal micro‑printer patent,
Monarch's moving 9‑pin matrix printer, and modern POS thermal‑head
mechanisms — bracket exactly this form factor. The design here is a
deliberate re‑use of that form factor for a field‑engineering job it
was never marketed for.

## Non‑goals

- Full 24" × 36" plan sheets (no compact device can do this well).
- Color output (single color, black, is enough for stakeout).
- Photo‑quality graphics (300+ dpi grayscale not required).
- Duplex printing.
- Any kind of connectivity that presumes cellular service on‑site.

## What this repo contains

Two things that a hardware team can pick up and continue:

1. **A design dossier** — mechanism choice, two candidate architectures
   (retrofit + clean‑sheet), power budget, BOM, mechanical layout,
   firmware architecture, data model. See the `docs/` sidebar starting
   with [`01-requirements.md`](01-requirements.md).
2. **A working software pipeline** — `pyfieldprint` reads
   LandXML / CSV / DXF, renders a 58 mm‑wide monochrome bitmap or an
   impact‑column text report, and previews to `.png` / `.txt` so a
   human can review every job before the paper roll is spent. This is
   the same pipeline that will drive the eventual MCU firmware over
   BLE / USB‑CDC.

## Two candidate builds at a glance

Both share: 58 mm paper, 4 × AA (or 3.7 V Li‑ion equivalent), BLE + USB‑C
link, IP54 housing, 250 – 400 g, ~150 × 90 × 45 mm envelope.

- **A. Retrofit** of a Casio HR‑200RC. Uses its unchanged drum + hammer
  print engine, feed motor, paper cutter, and case. A modern MCU PCB
  replaces the calculator PCB and drives the engine through the same
  connector. Consumable is one **IR‑40 ink roller** per ~9,000 lines
  and plain 58 mm paper. See [`docs/05`](05-retrofit-hr200rc.md).
- **B. Clean‑sheet** around a Fujitsu FTP‑628MCL / SII LTPA245 class
  thermal line head. 384 dots at 8 dots/mm across a 48 mm print
  width, giving both text and small graphics. Consumable is one
  58 mm thermal paper roll (~25–50 m); no ink at all. See
  [`docs/06`](06-cleansheet-thermal.md).

The recommendation ([§03](03-mechanism-selection.md)) is to
**build B first** (fastest path to a graphics‑capable prototype using
off‑the‑shelf parts) and **retain A as the archival‑ink variant** for
customers whose stakes will sit in the sun for months.
