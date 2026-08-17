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

## Table 2 — Variant B (clean sheet, **Fujitsu FTP‑623 primary**)

| Ref | Qty | Description | Part # / vendor | ≈ Unit $ |
|-----|:---:|-------------|-----------------|---------:|
| MECH | 1 | 58 mm thermal print mechanism | **Fujitsu FTP‑623MCL400** (front paper) or FTP‑623MCL402 (rear paper) | 42 / 55 |
| DRV_BRD | 1 | (Path 2a only) Fujitsu reference interface board with FTP‑623CU001 MCU + FTP‑633GA101 gate array | Fujitsu FTP‑623DCL002 | 25 |
| M1 | 1 | Paper stepper | Integrated in MECH above | (incl.) |
| U1 | 1 | BLE + MCU SoC | Nordic nRF52840‑QIAA | 7.50 |
| U2 | 1 | Battery charge IC | NXP TP4056 clone (or Microchip MCP73831) | 0.30 |
| U3 | 1 | ~~Boost converter for head rail~~ | **Not needed** — FTP‑623 accepts 4.2–8.5 V direct from a 2S Li‑ion pack (or 5S NiMH) | — |
| U4 | 1 | 3.3 V LDO 500 mA | TI TLV758P | 0.42 |
| U5 | 1 | Stepper driver | TI DRV8837 | 1.10 |
| U6 | 1 | (Path 2b only) Head strobe driver | 7 × N‑ch FETs, Diodes DMN3018LFB | 0.20 × 7 = 1.40 |
| U7 | 1 | 4 MB SPI NOR flash | Winbond W25Q32JV | 0.42 |
| U8 | 1 | USB‑C ESD + CC logic | STMicro USBLC6‑2SC6 + TI TUSB320 | 0.85 |
| U9 | 1 | Thermistor bias + ADC filter | discrete R + C | 0.10 |
| DIS1 | 1 | 128×64 OLED module | 0.96" SSD1306, I²C | 3.00 |
| SW1‑3 | 3 | Tact switch, panel | E‑Switch TL3305 | 0.35 |
| BAT | 1 (or 2) | Li‑ion cell(s). Single 3.7 V/2000 mAh cell with a boost is possible, but for FTP‑623 the intended pack is **2× Li‑ion in series (7.4 V nominal)** or 5×NiMH, so the head rail is direct. | 18650 protected cells | 3.50 × 2 = 7.00 |
| J1 | 1 | USB‑C receptacle | GCT USB4105 | 0.55 |
| J2 | 1 | Head FFC | comes with MECH | (incl.) |
| PCB | 1 | 4‑layer 1.0 mm ENIG, ~70 × 90 mm | JLCPCB | 14.00 |
| CASE | 2 | Injection‑moulded top + bottom shells, TPU corners | custom | 8.00 |
| CASE_GASKET | 1 | Silicone gasket for IP54 seam | custom | 1.20 |
| MISC | — | Passives, connectors, hardware | | 6.00 |
| **Path 2a total** (with FTP‑623DCL002 board) | | | | **~119** |
| **Path 2b total** (own driver, no DCL002 board) | | | | **~95** |

Wide‑temp alternate: swap `MECH` for a **Seiko LTP02‑245‑13** (~$38)
and re‑introduce U3 (boost to 5.5–9.5 V, TPS61030 or TPS61088,
~$2.20) plus a supervisor for the Vdd → Vp power sequencing (~$0.80).
Net delta over Path 2b: ~+$1 per unit, and you gain −10 °C operation
and 16 dots/mm vertical.

## Table 4 — Path 3 (Star Micronics MP411 dot matrix)

| Ref | Qty | Description | Part # / vendor | ≈ Unit $ |
|-----|:---:|-------------|-----------------|---------:|
| MECH | 1 | 9‑pin dot‑matrix mechanism | Star Micronics MP411MB‑24A (or MP412 tear‑bar) | 100 |
| CTL  | 1 | Companion control board (ESC/POS superset) | Star Micronics BD500 (BD500‑24) | 40 |
| CAB1 | 1 | Print head cable | Star flat cable 28×105, PN 30722040 | 4 |
| CAB2 | 1 | Power cable | Star cable unit 4×510C BD3, PN 80703420 | 3 |
| RIB  | 1 | Ribbon cassette | Star RC100B (black) or RC100P (purple) | 8 |
| U1   | 1 | BLE + MCU SoC (for BLE bridge to BD500's UART) | Nordic nRF52840‑QIAA | 7.50 |
| U2   | 1 | Battery charge IC | TP4056 clone | 0.30 |
| U3   | 1 | 24 V boost converter | TI TPS61088 (or 6× NiMH pack direct) | 3.00 |
| U4   | 1 | 3.3 V LDO 500 mA | TLV758P | 0.42 |
| DIS1 | 1 | 128×64 OLED | SSD1306 I²C | 3.00 |
| SW1‑3 | 3 | Tact switch | TL3305 | 0.35 |
| BAT  | 1 | Li‑ion 18650 | 2600 mAh | 4.00 |
| J1   | 1 | USB‑C receptacle | GCT USB4105 | 0.55 |
| PCB  | 1 | 4‑layer, ~90 × 90 mm | JLCPCB | 16.00 |
| CASE | 2 | Injection‑moulded shells | custom | 10.00 |
| MISC | — | Passives / connectors / cables / interface adapter | | 8.00 |
| **Path 3 total** | | | | **~208** |

Path 3 is heavier and larger than Path 2 primarily because of the
MP411 mechanism (~200 g vs the FTP‑623's ~75 g) plus the ribbon
cassette, and needs a chunkier 24 V boost. The trade you get in
exchange is plain paper + pigment ribbon + graphics — the *only*
option in this dossier that combines all three.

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
- The Fujitsu FTP‑623 family, Seiko LTP02 series, and the
  original Fujitsu FTP‑628 all sit behind the same L1 driver API
  in `firmware/reference-mcu/printhead.h`. Choose based on the
  build path you're on (see [`docs/13`](13-how-to-use-this-repo.md)):
  FTP‑623 for a lower‑BOM, battery‑direct design; LTP02 when
  −10 °C matters; FTP‑628 as a fallback if FTP‑623 lead time
  becomes an issue.
- Star Micronics MP411MB‑24A and BD500 are sold direct
  through Star Micronics OEM (US toll‑free 800‑STAR‑OEM ext. 512
  per `MP400_Spec.pdf` in the shared folder).
- All thermal paper vendors are commodity; there is no meaningful
  reason to specify one supplier. Prefer phenol‑free stock
  (Koehler Blue4est) for the crew's health.
