# 03 — Print‑mechanism selection

## Options considered

| Family | Example | Consumables | Graphics | Power / line | Archival | Complexity |
|--------|---------|-------------|----------|--------------|----------|------------|
| A. Drum + hammer, ink roller | Casio HR‑200RC, PR600M | 58 mm plain paper + IR‑40 roller | Text only (fixed glyphs on the drum) | Low: one stepper impulse + one solenoid per char | **Yes** — pigment ink | Medium (already integrated) |
| B. Drum + hammer, ribbon (2‑color) | Casio DR‑200R | Plain paper + ribbon cassette | Text only | Low | Yes | Medium; ribbon cost |
| C. Serial dot‑matrix moving head (9/24 pin) | Epson M‑160, Monarch EP 0 040 313 | Plain paper + ribbon | **Yes**, coarse | Medium: solenoids + head carriage motor | Yes | High (two motors, ribbon feed) |
| D. Thermal line head, 58 mm | Fujitsu FTP‑628MCL, SII LTPA245, APS ELM205 | **Thermal paper only** | **Yes**, 384 dots × N | Medium: switched‑resistor pulse per active dot | No — thermal paper fades in months of UV | Low (one stepper, no ribbon, one head) |
| E. Thermal transfer, 58 mm | Zebra ZQ‑style handhelds | Plain paper/label + ribbon | Yes | Medium | Yes | Higher; ribbon feed |
| F. Thermal‑inkjet cartridge (HP TIJ 2.5) | HP OfficeJet 250, ‌rugged marker cartridges | Plain paper + ink cartridge | Yes, best quality | High: inkjet firing needs regulated ink & high‑voltage swing | Yes | High; ink management in a dusty environment is a chronic problem |
| G. E‑paper "printer" (write‑by‑erase on a reusable EPD sheet, e.g. Rocketbook + printer) | RocketBook / Wemark | Zero (reusable) | Yes | Medium | N/A (erased) | Prototype‑only; no supply chain |
| H. Laser | Any office printer | Toner + drum | Best | Very high energy per line; hot fuser | Yes | Impractical for a hand‑held battery device |

## Scoring

Weights: energy per line ×3, consumables cost & sourcing ×3,
graphics capability ×2, archival ×1, complexity ×2, field
robustness ×2. Scores 1 (worst) – 5 (best):

| Option | Energy | Consumables | Graphics | Archival | Complexity | Robust | Weighted |
|--------|:------:|:-----------:|:--------:|:--------:|:----------:|:------:|:--------:|
| **A** Drum/hammer + roller | 5 | 5 | 1 | 5 | 4 | 5 | **56** |
| B Drum/hammer + ribbon | 5 | 3 | 1 | 5 | 3 | 4 | 46 |
| C Moving 9‑pin matrix | 3 | 4 | 3 | 5 | 2 | 3 | 39 |
| **D** Thermal line 58 mm | 4 | 4 | 5 | 2 | 5 | 4 | **53** |
| E Thermal transfer | 4 | 2 | 5 | 5 | 2 | 3 | 40 |
| F Inkjet TIJ 2.5 | 2 | 2 | 5 | 5 | 2 | 2 | 33 |
| G E‑paper | — | 5 | 5 | 1 | 1 | 2 | 27 |
| H Laser | 1 | 1 | 5 | 5 | 1 | 1 | 19 |

## Recommendation

**Build D (58 mm thermal line head) first, ship A (HR‑200RC retrofit) as
a companion "archival ink" SKU.**

Why in that order:

- D is the fastest path to a **graphics‑capable** field printer using
  parts you can buy today (Fujitsu FTP‑628MCL, SII LTPA245, APS ELM
  series — all with public interface specs and evaluation kits). It
  gives you strip plots, cross sections, QR codes, and the entire
  stakeout report family on one mechanism. Consumable is one very
  cheap paper roll and nothing else.
- A is the fastest path to a device that produces prints an
  inspector can **staple to a stake and leave in the sun for six
  months**, because it prints with pigment ink on plain paper. It is
  also delightfully simple: the mechanism is a shipping product with
  a 200 000‑line lifetime; the electronics you replace is one PCB.
- **Do not pick C or F.** C (moving 9‑pin matrix) is attractive on
  paper — it prints graphics on plain paper — but it costs you two
  motors, a ribbon, and roughly 4× the mechanical complexity of D
  for a slower print. F (inkjet) is even worse in a dusty vibration
  environment; you will spend the entire product lifecycle fighting
  clogged nozzles.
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
  length. Any of Fujitsu / SII / APS heads is available with an
  optional partial‑cut auto‑cutter that does exactly this.

The rest of the dossier assumes the D + A split.
