# 10 — BOM (bill of materials)

Two tables — one per variant — plus a shared "common" table.
Prices are indicative for prototype quantities (10 – 100 units) in
USD, sourced from Digi‑Key / Mouser / Farnell in mid‑2026. Not a
production quote.

## Table 1 — Variant A (retrofit) delta from a stock HR‑200RC

| Ref | Qty | Description | Part # / vendor | ≈ Unit $ |
|-----|:---:|-------------|-----------------|---------:|
| U1  | 1 | BLE + MCU SoC | Nordic nRF52840‑QIAA | 7.50 |
| U2  | 1 | 3.3 V LDO 500 mA | TI TLV758P | 0.42 |
| U3  | 1 | USB‑C ESD + CC logic | STMicro USBLC6‑2SC6, TI TUSB320 | 0.85 |
| U4  | 1 | 4 MB SPI NOR flash | Winbond W25Q32JV | 0.42 |
| U5  | 1 | Motor driver (feed stepper) | TI DRV8837 | 1.10 |
| U6  | 1 | Hammer solenoid driver | ON MC33879 (or equivalent 8‑ch low‑side) | 3.20 |
| DIS1 | 1 | 128×64 OLED module, I²C | 0.96" SSD1306 | 3.00 |
| SW1‑3 | 3 | Tact switch, panel | E‑Switch TL3305 series | 0.35 |
| J1 | 1 | USB‑C receptacle | GCT USB4105 | 0.55 |
| J2 | 1 | 12‑pin FFC to Casio mechanism | JAE FI‑12S‑1SH | 0.90 |
| PCB | 1 | 4‑layer 1.0 mm ENIG, ~50 × 90 mm | JLCPCB / OSHPark | 12.00 |
| CASE | 1 | Injection‑moulded keypad plate (hi‑vis) | custom | 4.00 |
| MISC | — | Passives, connectors, hardware | | 5.00 |
| **Retrofit PCB subtotal** | | | | **~38.90** |
| PRINTER | 1 | Casio HR‑200RC as sold | Casio | ~50.00 |
| **Total per unit** | | | | **~89** |

## Table 2 — Variant B (clean sheet)

| Ref | Qty | Description | Part # / vendor | ≈ Unit $ |
|-----|:---:|-------------|-----------------|---------:|
| MECH | 1 | 58 mm thermal print mechanism | Fujitsu FTP‑628MCL101 (no cutter) or FTP‑628MCL103 (with cutter) | 42 (101) / 70 (103) |
| M1 | 1 | Paper stepper | 20 mm bipolar, 4‑wire, integrated in MECH above | (incl.) |
| U1 | 1 | BLE + MCU SoC | Nordic nRF52840‑QIAA | 7.50 |
| U2 | 1 | Battery charge IC | NXP TP4056 clone (or Microchip MCP73831) | 0.30 |
| U3 | 1 | Boost converter for head rail | TI TPS61030 (5.5 → 7.4 V, 2 A) | 2.20 |
| U4 | 1 | 3.3 V LDO 500 mA | TI TLV758P | 0.42 |
| U5 | 1 | Stepper driver | TI DRV8837 | 1.10 |
| U6 | 1 | Head strobe driver | 7 × N‑ch FETs, Diodes DMN3018LFB | 0.20 × 7 = 1.40 |
| U7 | 1 | 4 MB SPI NOR flash | Winbond W25Q32JV | 0.42 |
| U8 | 1 | USB‑C ESD + CC logic | STMicro USBLC6‑2SC6 + TI TUSB320 | 0.85 |
| U9 | 1 | Thermistor bias + ADC filter | discrete R + C | 0.10 |
| DIS1 | 1 | 128×64 OLED module | 0.96" SSD1306, I²C | 3.00 |
| SW1‑3 | 3 | Tact switch, panel | E‑Switch TL3305 | 0.35 |
| BAT | 1 | Li‑ion cell, 3.7 V, 2000 mAh, 18650 or 103450 | any UN38.3 certified | 3.50 |
| J1 | 1 | USB‑C receptacle | GCT USB4105 | 0.55 |
| J2 | 1 | Head FFC | comes with MECH | (incl.) |
| PCB | 1 | 4‑layer 1.0 mm ENIG, ~70 × 90 mm | JLCPCB | 14.00 |
| CASE | 2 | Injection‑moulded top + bottom shells, TPU corners | custom | 8.00 |
| CASE_GASKET | 1 | Silicone gasket for IP54 seam | custom | 1.20 |
| MISC | — | Passives, connectors, hardware | | 6.00 |
| **Total per unit** | | | | **~94 (no cutter)** / **~122 (with cutter)** |

## Table 3 — Common consumables (per user, per year at moderate use)

| Item | Retrofit / year | Clean‑sheet / year |
|------|-----------------|---------------------|
| 58 mm × 30 m paper roll | ~6 | ~10 |
| IR‑40 ink roller | ~2 | 0 |
| Battery (charge or replace) | 12 × AA / yr | Li‑ion cycles: ~50 |

Approximate consumable spend per user per year: **$25 – $35** for
the retrofit (mostly ink rollers), **$15 – $25** for the clean sheet
(paper only). Both are dominated by the paper roll at ~$1.50/roll.

## What this BOM does not include

- Development kits (nRF Connect SDK is free; a couple of PPK‑II
  power‑profiling kits are ~$100 each).
- Certification. Budget ~$8 – 15 k per SKU for FCC 15B + 15C and CE
  RED at an external lab.
- Tooling: injection‑mould tooling for the keypad plate (variant A)
  or the two shells (variant B). Budget $15 – 30 k for aluminium
  soft tools per variant.

## Sourcing notes

- Casio HR‑200RC is stocked worldwide via Casio's calculator supply
  chain; MOQ from distributors is low.
- Fujitsu FTP‑628MCL, SII LTPA245, and APS ELM205 are all
  interchangeable at the L1 driver level. Choose based on lead
  time — as of mid‑2026, Fujitsu has the best availability from
  Marubun / Digi‑Key in the US, SII from Farnell in EU.
- All thermal paper vendors are commodity; there is no meaningful
  reason to specify one supplier. Prefer phenol‑free stock
  (Koehler Blue4est) for the crew's health.
