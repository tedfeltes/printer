# 02 — Reference devices (from the shared Drive folder)

The shared folder collects 19 documents that together describe the
entire class of *compact, narrow‑roll, low‑power printing mechanisms*
we can draw from — and, since the folder was updated, also **the exact
part datasheets we target** on the clean‑sheet builds. This page
distills what each contributes to the design. File names match the
Google Drive folder.

## Modern printing calculators (Casio HR / DR family)

| PDF | Model | Paper | Print engine | Consumable | Power | Speed | Life |
|-----|-------|-------|--------------|------------|-------|-------|------|
| `HR-8RC_WA_EN.pdf` / `hr-8rce.pdf` | Casio HR‑8RC / HR‑8RCE | 58 mm | Drum + hammer | IR‑40 ink roller | 4 × AA or AD‑A60024 (6 V, 240 mA) | 2 LPS | — |
| `HR-10RC_WA_EN.pdf` | Casio HR‑10RC | 58 mm | Drum + hammer | IR‑40 | 4 × AA | 2 LPS | — |
| `HR-170RC_200RC_WA_EN.pdf` | Casio HR‑170RC / HR‑200RC | 58 mm × 80 mm ⌀ | Drum + hammer | IR‑40 | 4 × AA (R6C/R6P/LR6) or AD‑A60024; CR2032 memory backup | 1.6 LPS | **~200 000 lines** |
| `DR-200R_EN.pdf` | Casio DR‑200R | 58 mm | Drum + hammer, **2‑color ribbon** | Printer ribbon | AC (label on unit); 0.3 W standby | — | — |
| `pr600m_sheet.pdf` | Aurora PR600M | 58 mm | Drum + hammer | NR40 ink roller | Battery + AC/DC | 1.6 LPS | — |
| `0900766b81398eac.pdf` | Casio HR‑8TEC data sheet | 58 mm (inner P‑5825 or outer roll) | Drum + hammer | IR‑40 | 4 × AA + optional AD‑A60024 | 1.6 LPS | — |

Design implication: **58 mm × ~80 mm outer‑diameter plain‑paper roll,
IR‑40 ink roller, 1.6 – 2 LPS, 4 × AA, ~200 k‑line lifetime, 0–40 °C**
is a completely proven, world‑sourceable envelope. Anything we design
that stays inside these bounds inherits its supply chain (paper rolls,
ink rollers, AA cells, AC adaptors, spare parts) for free.

The HR‑170RC / HR‑200RC manual is the most useful single document — it
gives explicit battery‑life numbers ("approximately 3 000 consecutive
lines of `555555M+` with display") that we can turn into a real‑world
power budget in [`docs/08`](08-power-budget.md).

## The clean‑sheet print engines we actually build with

These four datasheets are the concrete parts named in
[`docs/06`](06-cleansheet-thermal.md), [`docs/10`](10-bom.md), and
[`docs/13`](13-how-to-use-this-repo.md).

### `ftp-623mcl400_402.pdf` — Fujitsu FTP‑623MCL400 / FTP‑623MCL402 (**primary pick**)

Battery‑driven 2"/58 mm micro thermal line printer, designed by
Fujitsu Components explicitly for portable equipment.

| Spec | Value |
|------|------|
| Print method | Thermal line, 384 dots, 8 dots/mm, 48 mm print width |
| Print speed | **57.5 mm/s** (460 dot‑lines/s, ~23 char lines/s) at 7.2 V, 1‑ply, double density |
| Head drive voltage | **4.2 – 8.5 V DC direct from battery** (4–5 Ni‑Cd/Ni‑MH cells or 2 Li‑ion), **no boost regulator required** |
| Head peak current | ~3.0 A @ 7.2 V, 100 % ratio |
| Motor current | ~0.7 A average |
| Logic supply | 5 V ± 5 %, 0.15 A |
| Mechanism mass | ~75 g |
| Mechanism dimensions | 73 × 49 × 20 mm (excluding knob/lever/FPC) |
| Life | 1×10⁸ pulses/dot; 50 km wear @ 25 % ratio |
| Interface | Centronics standard or bus interface |
| Sensors | Head temp thermistor, paper‑out / mark photointerrupter, head‑up microswitch |
| Companion silicon (optional) | FTP‑623CU001 MCU + FTP‑633GA101 gate array; reference interface board **FTP‑623DCL002** |
| Operating temp | +5 to +40 °C (guaranteed density); works 0 to 40 °C |
| Paper paths | Front, rear (‑402 variant), top |

Why we make this the primary print engine on Path 2: the
direct‑battery‑drive design means we can delete the boost converter
from the BOM in [`docs/10`](10-bom.md), which is one fewer part,
one fewer point of failure, and slightly higher efficiency. Fujitsu
also ships a reference interface board (FTP‑623DCL002) that you can
optionally use as your driver so first‑prototype bring‑up doesn't
depend on writing your own strobe firmware.

### `LTP02-245-13_datasheet.pdf` — Seiko Instruments LTP02‑245‑13 (wide‑temp alternate)

The same class of head from Seiko Instruments. Chosen as an
alternate when winter‑construction operation matters.

| Spec | Value |
|------|------|
| Print method | Thermal line, 384 dots, **8 dots/mm H × 16 dots/mm V** (higher vertical resolution than FTP‑623) |
| Simultaneously activated dots | 45 (≈ 9 strobe groups) |
| Paper feed pitch | 0.03125 mm (very fine) |
| Print speed | 100 mm/s max |
| Vp head supply | 5.5 – 9.5 V — **needs boost from a 3.7 V cell** |
| Vdd logic | 3.0 – 3.6 V |
| Vp head peak current | 2.64 A @ 9.5 V |
| Motor current | 0.60 A max |
| Vdd logic current | 0.10 A max |
| Mechanism mass | ~28 g |
| Mechanism dimensions | 67.3 × 18.1 × 30.0 mm |
| Operating temp | **−10 to +50 °C** (wider than FTP‑623) |
| Power sequencing | Vdd before Vp at power‑up; reverse at shutdown |
| Notes | Requires ≥ 48 back‑feed steps at init & after every backfeed / cut to remove backlash |

Why we keep it in play: the −10 °C low end is what makes it a
better fit for construction sites in the northern US, Canada, or
mountain jobs where morning temperatures below the Fujitsu head's
+5 °C guaranteed range are routine.

### `MP400_Spec.pdf` — Star Micronics MP411MB‑24A + BD500 (Path 3 archival+graphics)

The **plain paper + ribbon + graphics** option — the only compact
mechanism in the reference set that gets you both variant B's
graphics and variant A's archival ink at the same time.

| Spec | Value |
|------|------|
| Print method | 9‑pin serial dot‑matrix, ribbon (RC100B black or RC100P purple) |
| Print speed | > 5 LPS @ 32 columns, > 6 LPS @ 24 columns |
| Paper width | 57.5 ± 0.5 mm or 44.5 ± 0.5 mm (selectable) |
| Print width | 48 mm (57.5 mm paper) / 35 mm (44.5 mm paper) |
| Resolution | 160 dots/line |
| Print columns | 32 / 24 |
| Character size | 7 × 9 or 5 × 9 |
| Reliability | 9 million lines (MCBF); 100 million char print head life |
| Multi‑copy | Original + 2 copies (impressive: this is what makes the tag survivable) |
| Operating voltage | 24 V DC (motor) + 5 V DC (sensors) |
| Companion control board | Star BD500 (BD500‑24) — speaks ESC/POS superset |
| Interface | 5320‑26A Molex flat cable |
| Consumable | Ribbon cassette RC100B (~30 000 chars) |
| Tear‑bar variant | MP412 |

Why we include it as Path 3 in [`docs/13`](13-how-to-use-this-repo.md):
this is the answer to "I want pigment on plain paper *and* graphics"
that neither the HR‑200RC (no graphics) nor the FTP‑623 (thermal
paper, not archival) can give you.

### `mx80ftu1.pdf` — Epson MX‑80 F/T operation manual (dot‑matrix reference)

The 1981 Epson MX‑80 F/T is the canonical 9‑pin dot‑matrix wire‑
hammer printer. Way too big for a portable field device, but
included in the reference set as the primary source of truth for
how a wire‑hammer engine handles fanfold vs. roll paper, ribbon
feed timing, and the DIP‑switch‑based configuration UI. If we ever
extend Path 3 with a *fanfold* stakeout variant, this manual is the
reference.

## Historical thermal micro‑printers

- **`HP_29C_CALCULATOR_RESTORATION_revJ.pdf`** — restoration notes for
  HP's Woodstock generation, which shipped as an HP‑19C variant with a
  built‑in thermal printer. Confirms that a thermal head + aluminized
  paper mechanism has been fielded in a hand‑held battery calculator
  since the mid‑1970s. Nothing new in mechanism terms; this is the
  proof‑of‑concept that a low‑energy thermal print engine can live in
  a pocket instrument.
- **`US3819921.pdf`** — Kilby / Merryman / Van Tassel (TI, 1971),
  *"Miniature electronic calculator"*. The abstract explicitly calls
  out "a visual display using a semiconductor array, as for a thermal
  printer for printout." This is the seminal patent on integrating a
  thermal print head into a hand‑held calculator. Its content is now
  historical (expired), but the packaging pattern — batteries +
  keyboard + display + thermal head in one enclosure — is what we
  reproduce for the clean‑sheet variant.

## Moving‑head matrix printer (label / tag class)

- **`EP0040313B1.pdf`** — Monarch Marking Systems (Pou, 1981),
  *"Matrix printer"*. A movable print head carrying two columns of
  actuable print elements sweeps across the paper, and elements are
  fired at horizontally programmable time offsets to fine‑position
  each dot. The patent explicitly notes the mechanism is agnostic to
  the actuation method: "although a magnetically actuated wire
  printing head is illustrated, the actual printing mechanism need
  not be mechanical or electromagnetic, and various printing
  mechanisms, such as thermal, ink spray or other printing
  mechanisms may be used." It also describes a **paper cutter driven
  by control logic** — the same cut‑to‑tag feature we want for stake
  tags (F‑2).

  This is the option we consider in
  [`docs/03`](03-mechanism-selection.md) when we want plain‑paper
  archival prints *and* dot‑addressable graphics on the same
  mechanism. The patent has long since expired, so the mechanism
  design is unencumbered.

## Casio system‑integration patents

- **`EP2323042A2.pdf`** — Casio (Muraki, 2010). A calculator UI that
  steps a user through the operator‑priority evaluation of a formula.
  Not a printer patent, but exactly the interaction model we adopt for
  the phone‑side preview: the operator sees the stakeout math (e.g.
  `Δstation = STA_target − STA_current; Δoffset = ...`) step‑by‑step
  before confirming the print. See [`docs/09`](09-data-model.md).
- **`US7791568.pdf`** — Casio (Yamada / Takei, 2010). Current‑drive
  scheme for a passive‑matrix OLED display panel. Useful for the
  128×64 status display called out in [`docs/01`](01-requirements.md)
  I‑3 if we choose PMOLED over reflective LCD; if we use a segment
  LCD like the HR‑200RC's, this patent is not directly needed.

## Background

- **`Casio121B.pdf`** — reverse‑engineered schematic of a 1960s
  Casio 121B all‑discrete‑logic desktop calculator + printer. Useful
  only as context for how one used to build such a device before
  MCUs. We are not going to build with discrete DTL gates.
- **`dot-matrix-printer-1.pdf`** — a general primer on how dot matrix
  print heads (serial and line) work. Corroborates the mechanism
  taxonomy in [`docs/03`](03-mechanism-selection.md).
- **`IJRAR23B2917.pdf`** — a student paper on implementing a signed
  binary calculator on a Nexys A7 FPGA. Off‑topic for the printer
  proper, but reminds us that an FPGA‑only implementation is
  possible; we choose an MCU because it is cheaper, lower‑power,
  and the vast majority of what we do is I/O + timers, which MCUs
  do better than FPGAs of comparable cost.

## Summary of what we borrow

- **Form factor and paper standard**: 58 mm, ~80 mm ⌀ roll, from the
  Casio HR family.
- **Battery envelope**: 4 × AA (retrofit) or an equivalent 3.7 V Li‑ion
  cell (clean sheet), from the same family.
- **Print engine (retrofit variant)**: the entire HR‑200RC mechanism,
  used verbatim.
- **Print engine (clean‑sheet variant B, primary)**: **Fujitsu
  FTP‑623MCL400** (or FTP‑623MCL402 for rear paper), driven either
  from the FTP‑623DCL002 reference interface board or by our own
  nRF52840 + strobe FETs. This is the direct lineage of Kilby's
  1971 device and the HP‑19C, in a 2019‑era part that runs
  directly off a 4.2 – 8.5 V battery pack.
- **Print engine (clean‑sheet variant B, wide‑temp alt)**: **Seiko
  Instruments LTP02‑245‑13**, when the extra −10 °C cold rating
  and 16 dots/mm vertical resolution matter enough to pay for a
  boost converter.
- **Print engine (clean‑sheet Path 3, archival + graphics)**: **Star
  Micronics MP411MB‑24A** dot‑matrix mechanism with the **BD500**
  ESC/POS control board.
- **Data‑cut mechanism**: from EP 0 040 313 B1, a control‑logic
  driven cutter for stake‑tag mode.
- **UI pattern**: step‑through math preview, from EP 2 323 042 A2.
