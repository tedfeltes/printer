# 05 — Variant A: Casio HR‑200RC retrofit

## Why this variant exists

The HR‑200RC is a printing calculator that Casio has shipped
unchanged for years. Its mechanism is:

- 58 mm plain paper roll (~80 mm ⌀), the industry POS standard;
- a **type‑drum with a hammer bank** printing one column at a time,
  inked from a passing **IR‑40 ink roller** — a small pigment‑ink
  cartridge;
- a paper stepper motor and paper cutter behind the platen;
- 4 × AA cells (R6P / R6C / LR6) or the AD‑A60024 6 V / 240 mA
  wall adaptor;
- a CR2032 lithium cell to hold memory;
- specified for ~200 000 lines mechanism life and ~3 000 lines per
  fresh AA set;
- 0 °C – 40 °C operation; 670 g including batteries.

The retrofit rips out only the calculator PCB and its keypad, and
replaces them with our field‑printer PCB. Everything mechanical is
untouched, so we inherit Casio's tooling, spare‑parts network, and
IR‑40 supply chain.

## Physical modifications

- **Keypad plate**: replaced with a moulded plate carrying `PRINT`,
  `FEED`, `POWER`, a 128×64 monochrome OLED, and a USB‑C jack.
  Screw holes and the JEB perimeter of the HR‑200RC top shell are
  preserved.
- **PCB**: new 4‑layer board matching the HR‑200RC PCB perimeter
  and mounting points, with the same connector on the same edge to
  the mechanism ribbon.
- **Battery bay**: unchanged. The 4 × AA socket carries through as
  the primary power source. (Optionally, we ship a drop‑in
  eneloop‑cage that includes a small charge PCB; the 4 × AA envelope
  is preserved either way.)
- **Adaptor jack**: reused; behind it we place a TP4056 for
  eneloop charging, or a diode drop for the alkaline case.
- **Case colour**: dyed in a hi‑vis orange or safety yellow so the
  device stands out from a Casio calculator visually and can never
  be confused for one in an audit.

## Signal mapping

The HR‑200RC mechanism connector (documented in the service
literature; verify against the actual PCB before ordering the
retrofit board) carries these functional signals. We rename them
for our firmware:

| Retrofit signal | Direction | Meaning |
|-----------------|-----------|---------|
| `DRUM_STEP`     | out       | Advance type drum by one column position |
| `DRUM_HOME`     | in        | Optical home sensor for the drum |
| `HAMMER_STROBE[0..N]` | out | Bank of hammer solenoid enables (see note) |
| `PAPER_STEP`    | out       | Paper feed stepper step pulse |
| `PAPER_DIR`     | out       | Paper feed direction (normally forward) |
| `PAPER_OUT`     | in        | Photointerrupter over the platen |
| `INK_HOME`      | in        | Ink‑roller home / installed sensor |
| `MOT_VBAT`      | pwr       | Motor supply (from 6 V battery rail) |
| `LOGIC_3V3`     | pwr       | Logic supply from our own LDO |

Note on the hammer bank: the HR‑200RC uses a single hammer
scanned across drum positions. The retrofit firmware sequences
one `HAMMER_STROBE` per glyph position after positioning the drum,
exactly as the Casio logic did.

`PAPER_OUT` maps to Casio's `P--Error` condition
(`HR-170RC_200RC_WA_EN.pdf` p. 1). The firmware surfaces it on
the OLED as `PAPER OUT / TAP FEED TO RECOVER`, matching the
manual's user‑facing behaviour.

## What we lose vs. the clean‑sheet variant

- **Graphics**: none. The drum carries a fixed glyph set. Strip
  plots are out. This is why variant A is intended as a companion
  SKU rather than the primary product.
- **Speed**: 1.6 LPS. Fine for stakeout reports; slow if you asked
  it to render a page of small text.
- **Character set**: the HR‑200RC drum has digits, arithmetic
  symbols, and a small tab of alphabetic characters. Our firmware
  restricts the report renderer to the drum's actual glyphs; see
  `pyfieldprint.report.impact_charset`.

## What we gain

- **Archival ink** on plain paper. The output is legal‑exhibit
  grade — pigment on cellulose — and survives sun and mild
  moisture the way a stapled stake tag needs to.
- **Zero mechanism engineering effort**. The mechanism is a
  shipping product with a global spare‑parts network; the IR‑40
  roller is stocked by every office‑supply store.
- **Sub‑1 W steady state**. See [`docs/08`](08-power-budget.md).
- **Certifications shortcut**: everything in the mechanism is
  already CE / FCC as sold; we only need to certify our
  replacement PCB and the BLE radio.

## BOM delta from a stock HR‑200RC

Full BOM in [`docs/10`](10-bom.md). The delta from a stock unit:

- Remove: calculator PCB, keypad plate, keypad rubber.
- Add: field‑printer PCB (see [`docs/10`](10-bom.md) table 2), new
  moulded keypad plate + 3 tact switches + OLED + USB‑C jack,
  short FFC from PCB to mechanism.

## Development order for this variant

1. Buy 3 units of HR‑200RC.
2. Reverse‑engineer the mechanism connector against the service
   manual; confirm which pins carry which signals with a scope.
3. Build "PCB v0" as a wire‑wrap: an nRF52840‑DK talking to the
   mechanism through hand wires. First goal: print a single line
   of "PT 47 STA 14+22.50".
4. Design "PCB v1": production shape and mounting, still 0402 hand‑
   assembly. Runs the full firmware.
5. Refresh moulding on the keypad plate.
6. Certify the radio and hand off to manufacturing.
