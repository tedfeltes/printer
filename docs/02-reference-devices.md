# 02 — Reference devices (from the shared Drive folder)

The shared folder collects 15 documents that together describe the
entire class of *compact, narrow‑roll, low‑power printing mechanisms* we
can draw from. This page distills what each contributes to the design.
File names match the Google Drive folder.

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
- **Print engine (clean‑sheet variant)**: a modern integrated
  58 mm thermal line head, in the direct lineage of Kilby's 1971
  device and the HP‑19C.
- **Data‑cut mechanism**: from EP 0 040 313 B1, a control‑logic
  driven cutter for stake‑tag mode.
- **UI pattern**: step‑through math preview, from EP 2 323 042 A2.
