# 12 — Roadmap and open questions

## Roadmap

Milestones ordered by dependency, not by calendar. Each milestone is
scoped as "one focused work stream" — how long each takes depends
on the assigned engineer.

### M0 — Software pipeline (this repo, done)

- `pyfieldprint` package: CSV / LandXML / DXF parsing.
- Impact‑column report renderer + PNG preview.
- Thermal‑head strip‑plot rasterizer + PNG preview.
- ESC/POS bytestream writer (write to a file or a serial port).
- CLI, tests, sample data.

### M1 — Bench prototype of variant B (clean sheet)

- Buy a Fujitsu FTP‑628MCL evaluation kit + a paper spool.
- Wire the head to an nRF52840 DK on a solderless proto.
- Port `printhead_ftp628.c` from the datasheet against the actual
  head; confirm strobe timings on a scope.
- End‑to‑end: iPhone → BLE NUS → `pyfieldprint` on the phone (or
  its native port) → ESC/POS → head → paper.

### M2 — Bench prototype of variant A (retrofit)

- Buy 3 HR‑200RC units, sacrifice one for connector mapping.
- Verify signal mapping in `docs/05-retrofit-hr200rc.md` against a
  scope.
- Wire an nRF52840 DK to the mechanism through hand wires.
- Print a stakeout report on the actual drum + hammer engine.

### M3 — PCB v1 for both variants

- Route PCBs; hand‑assemble 5 units each.
- Bring‑up in Zephyr; enable USB‑CDC + BLE NUS + head + stepper +
  paper‑out + OLED.
- Ship 3 units of each to two survey crews for a two‑week field
  trial. Collect a written log of every job printed and every
  failure.

### M4 — Enclosures

- ID/CMF for both shells (variant A keypad plate, variant B
  full shell pair).
- Soft aluminium tools; 100 units off each.
- Reprise M3 field trial with the enclosed units for one month.

### M5 — Regulatory + first production

- FCC 15B (unintentional) + 15C (BLE) at an external lab.
- CE RED + EN 55032 Class B.
- 500‑unit production run per SKU.

## Open questions

- **Q1.** Casio's HR‑200RC mechanism connector pinout is not
  publicly documented at the signal level. Do we have the service
  manual, or does the first hour of M2 include a scope + logic
  analyser session? *Recommendation: buy a sacrificial unit, budget
  4 hours of bench time.*
- **Q2.** Is there a customer where variant A's archival ink is a
  *hard* requirement, or is variant B alone enough for the initial
  launch? If A is not required, skip M2 and ship only B.
- **Q3.** Which host devices do we target for the first release
  of the phone app? iOS + Android + a data‑collector vendor
  ecosystem (Trimble Access, Carlson SurvCE, etc.) is three
  distinct integrations. Suggest: iOS + `pyfieldprint` CLI first
  (which any data collector can be pointed at via USB‑CDC),
  Android second, data‑collector plugin third.
- **Q4.** Thermal paper storage. A phenol‑free thermal roll left on
  a truck dash at 60 °C will discolour. Do we specify an
  aluminised foil pouch as an accessory? *Recommendation: yes,
  include one 5‑pouch pack per device at first sale.*
- **Q5.** Does the F‑7 audit trail need to be signed (cryptographic
  proof that the operator initials are real)? If the customer is a
  DOT that requires signed field records, we need to add an
  operator PIN + HMAC on every job header.
- **Q6.** How much of the DXF subset in `docs/09` is really needed
  in the field vs. "surveyors already flatten to CSV in the
  office"? *Recommendation: ship CSV + LandXML only in v1, add
  DXF strip‑plot in v1.1 once we know what our customers actually
  bring on site.*
- **Q7.** Any need for a black + red 2‑color output (like the
  DR‑200R)? Would be useful to distinguish CUT (red) vs FILL
  (black) on stake tags. Cost: switch from FTP‑628 (mono thermal)
  to a 2‑color thermal head (e.g. SII LTPZ245 with 2‑color
  paper) — ~$20 more BOM, single vendor, slightly reduced print
  speed. *Recommendation: parking for v2 unless a lighthouse
  customer asks.*

## Assumptions to validate before M3

- The Fujitsu FTP‑628MCL head can start printing within 2 s of a
  power‑up (N‑5). Datasheet says warm‑up is negligible, but bench
  measurement required.
- 4 × AA on the retrofit really delivers 300 lines/day for ~60
  days (see [`docs/08`](08-power-budget.md)). We derived the
  number from the Casio manual's own claim; PPK‑II inline
  measurement required.
- 1.2 m drop test survives an accidental door pop with a fresh
  roll installed. Bench drop rig, 3 axes × 4 corners × 3 drops.

## Things this dossier deliberately punts on

- Cellular connectivity. Not in scope; a field crew's phone is
  always in range over BLE.
- Backup print‑engine sourcing risk. Fujitsu, SII, and APS all
  ship the same class; if Fujitsu EOLs the 628, migrate to SII
  LTPA245 without a case tooling change.
- Full‑page (A4 / letter) output. Explicitly a non‑goal; there
  is no compact device on the market that does full‑page printing
  from a battery.
