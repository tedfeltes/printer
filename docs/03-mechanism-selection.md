# 03 — Print‑mechanism selection

## Options considered

| Family | Example (real part) | Consumables | Graphics | Power / line | Archival | Complexity |
|--------|---------------------|-------------|----------|--------------|----------|------------|
| A. Drum + hammer, ink roller | **Casio HR‑200RC**, PR600M | 58 mm plain paper + IR‑40 roller | Text only (fixed glyphs on the drum) | Low: one stepper impulse + one solenoid per char | **Yes** — pigment ink | Medium (already integrated) |
| B. Drum + hammer, ribbon (2‑color) | Casio DR‑200R | Plain paper + ribbon cassette | Text only | Low | Yes | Medium; ribbon cost |
| C. Serial dot‑matrix moving head (9‑pin) | **Star Micronics MP411MB‑24A** + BD500; Monarch EP 0 040 313 | Plain paper + ribbon cassette (RC100B, ~30 k chars) | **Yes**, 160 dots/line, 32/24 col | Medium: solenoids + head carriage motor; 24 V rail | **Yes** — pigment ribbon on plain paper, and prints an original + 2 carbon copies | High (two motors, ribbon feed) |
| D. Thermal line head, 58 mm | **Fujitsu FTP‑623MCL400** (primary), Seiko LTP02‑245‑13 (wide‑temp), APS ELM205 | **Thermal paper only** | **Yes**, 384 dots × N | Medium: switched‑resistor pulse per active dot | No — thermal paper fades in months of UV | Low (one stepper, no ribbon, one head); FTP‑623 can be driven directly from battery, no boost |
| E. Thermal transfer, 58 mm | Zebra ZQ‑style handhelds | Plain paper/label + ribbon | Yes | Medium | Yes | Higher; ribbon feed |
| F. Thermal‑inkjet cartridge (HP TIJ 2.5) | HP OfficeJet 250, ‌rugged marker cartridges | Plain paper + ink cartridge | Yes, best quality | High: inkjet firing needs regulated ink & high‑voltage swing | Yes | High; ink management in a dusty environment is a chronic problem |
| G. E‑paper "printer" (reusable EPD sheet) | RocketBook / Wemark | Zero (reusable) | Yes | Medium | N/A (erased) | Prototype‑only; no supply chain |
| H. Laser | Any office printer | Toner + drum | Best | Very high energy per line; hot fuser | Yes | Impractical for a hand‑held battery device |

## Scoring

Weights: energy per line ×3, consumables cost & sourcing ×3,
graphics capability ×2, archival ×1, complexity ×2, field
robustness ×2. Scores 1 (worst) – 5 (best):

| Option | Energy | Consumables | Graphics | Archival | Complexity | Robust | Weighted |
|--------|:------:|:-----------:|:--------:|:--------:|:----------:|:------:|:--------:|
| **A** Drum/hammer + roller (Casio HR‑200RC) | 5 | 5 | 1 | 5 | 4 | 5 | **56** |
| B Drum/hammer + ribbon (Casio DR‑200R) | 5 | 3 | 1 | 5 | 3 | 4 | 46 |
| **C** Moving 9‑pin matrix (Star MP411 + BD500) | 3 | 4 | 3 | 5 | 2 | 3 | **39** |
| **D** Thermal line 58 mm (**Fujitsu FTP‑623MCL400**) | 4 | 4 | 5 | 2 | 5 | 4 | **53** |
| E Thermal transfer | 4 | 2 | 5 | 5 | 2 | 3 | 40 |
| F Inkjet TIJ 2.5 | 2 | 2 | 5 | 5 | 2 | 2 | 33 |
| G E‑paper | — | 5 | 5 | 1 | 1 | 2 | 27 |
| H Laser | 1 | 1 | 5 | 5 | 1 | 1 | 19 |

## Recommendation

**Build D (Fujitsu FTP‑623MCL400 58 mm thermal) first as the primary
product. Ship A (Casio HR‑200RC retrofit) as the "archival‑ink" SKU.
Keep C (Star MP411 + BD500) available as the archival‑ink‑with‑graphics
option for customers who need both.**

Why in that order:

- **D (Fujitsu FTP‑623MCL400)** is the fastest path to a
  **graphics‑capable** field printer. The `ftp-623mcl400_402.pdf`
  datasheet in the shared folder explicitly targets our use case
  ("suitable for portable equipment that requires compact, light
  weight components") and lists 4.2–8.5 V direct battery drive — no
  boost converter needed. Fujitsu also sells the FTP‑623DCL002
  reference interface board so first‑prototype bring‑up can use
  Fujitsu's own driver silicon (FTP‑623CU001 MCU +
  FTP‑633GA101 gate array) and skip writing our own strobe firmware
  until we're optimising.
- **A (Casio HR‑200RC)** is the fastest path to a device that produces
  prints an inspector can **staple to a stake and leave in the sun for
  six months**, because it prints with pigment ink on plain paper. It
  is also delightfully simple: the mechanism is a shipping product
  with a 200 000‑line lifetime; the electronics you replace is one
  PCB.
- **C (Star MP411MB‑24A + BD500)** is the only option that gives
  archival ink *and* graphics on the same device. The BD500 control
  board already speaks an ESC/POS superset, so the `pyfieldprint`
  pipeline drives it unchanged. The cost is a 24 V rail (a chunkier
  boost converter or a 6‑cell NiMH pack) and a ribbon consumable
  (RC100B, ~30 000 chars). Reserve it for the customer who explicitly
  asks for "plain‑paper strip plots that survive the summer".
- **Do not pick F** (inkjet) — you will spend the entire product
  lifecycle fighting clogged nozzles in a dusty vibration environment.
- **Do not pick H** (laser) at all for a battery device — a fuser at
  ~180 °C is a non‑starter on 4 × AA.

## What the reference material tells us

- The **HR‑200RC manual** claims ~3 000 lines per 4 × AA set with the
  display on. Even after we discount for a chattier real workload,
  that's ~30 field‑days between battery changes on the retrofit
  variant. The mechanism life is 200 000 lines — call it ~ten years
  in daily use. See [`docs/08`](08-power-budget.md).
- The **HP‑29C / HP‑19C precedent** and **US 3,819,921 (Kilby)**
  show that thermal micro‑printers have run inside pocket
  calculators on modest cell counts since 1975. There is no
  physics‑level reason a modern thermal head can't hit our N‑2
  battery target on 3.7 V × 2 000 mAh. See [`docs/08`](08-power-budget.md).
- The **Monarch EP 0 040 313 B1** patent's paper‑cutter under
  control‑logic is exactly what we want for stake‑tag mode: cut
  after a variable number of lines rather than after a fixed roll
  length. The FTP‑623MCL402 rear‑paper variant plus its cutter
  option, and the Star MP412 tear‑bar variant, both do this.

The rest of the dossier assumes the **D + A + C** split — see
[`docs/13-how-to-use-this-repo.md`](13-how-to-use-this-repo.md) for
the concrete "what you buy, in what order, for each of these paths"
guide.
