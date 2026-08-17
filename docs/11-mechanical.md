# 11 — Mechanical layout

Two builds, one design language.

## Common design language

- Hi‑vis safety yellow or safety orange top shell so the device
  cannot be confused for a calculator, phone, or radio in an audit
  photograph.
- Rubber overmoulded corners; front + back are hard shell.
- Belt clip loop and 6 mm lanyard slot on the top rear.
- IP54 gasket in the top/bottom seam (silicone bead, 1.5 × 1.5 mm).
- USB‑C jack is behind a captive silicone plug (kept in the housing
  by a tether). Plug open only while charging.
- Print exit slot along the top edge, with a stainless tear bar
  for the retrofit (no cutter) and a slot for the auto‑cutter on
  the clean‑sheet build with a cutter mechanism.
- OLED window is polycarbonate, hard‑coated for scratch and low
  reflectance in sun.

## Variant A — HR‑200RC retrofit envelope

Casio's own case dimensions are reused verbatim:

- **195 mm (W) × 313 mm (D) × 64.7 mm (H)** including roll holders.
- **670 g** with 4 × AA loaded, no case‑colour change.

Modifications:

- Top keypad plate replaced (see `docs/05`). Same screw pattern.
- Rubber corner overmould glued to the four corners; adds ~2 mm to
  each side.
- Bottom pad relocated so the device rests level on a truck bed.

No mould tooling changes to the mechanism half.

## Variant B — clean‑sheet envelope

Target envelope:

- **170 mm (W) × 90 mm (D) × 45 mm (H)**, 320 g including a fresh
  58 mm × 30 m roll.
- Roll bucket fits an 80 mm ⌀ roll (same paper as the retrofit).
- Paper path is a single 180° wrap: bucket at the bottom, over the
  head, out the top of the case.
- Head module is spring‑loaded onto the platen roller inside a
  hinged door on the top face; open the door → change paper in ~10 s
  with one hand.

Cross‑section, seen from the operator side:

```
   ┌───────────────────────────────────┐
   │  OLED  ▁▁▁     [PWR][FEED][PRINT] │  ← top face, keypad
   ├───────────────────────────────────┤
   │                                   │
   │   ┌─────────┐          ─────      │  ← hinged door (paper out)
   │   │  head   │═══════(platen)══════│
   │   │ module  │                     │
   │   └─────────┘                     │
   │                                   │
   │   ┌────────────────────────────┐  │
   │   │       paper roll bucket    │  │  ← 80 mm ⌀ well
   │   │            ●               │  │
   │   └────────────────────────────┘  │
   │                                   │
   │   ┌────────┐  ┌──────────────┐   │
   │   │ battery │  │ PCB tray    │   │
   │   └────────┘  └──────────────┘   │
   └───────────────────────────────────┘
```

## Vibration and drop

- 4 × M2 threaded inserts into the bottom shell for the PCB;
  captive silicone bumpers under each PCB corner.
- Battery held with a spring‑loaded clip in the bottom shell,
  padded with a 1 mm PORON pad on both faces.
- Rubber corners tuned for a 1.2 m drop onto plywood in a
  fresh‑roll orientation without opening the paper door (per N‑4).

## Serviceability

- Roll change: pop door, drop in fresh 58 mm roll, feed paper
  through the head, close door. ~10 s, no tools.
- Ink roller change (variant A): open the ink‑roller cover, twist
  the IR‑40 90°, lift out, drop new one in. ~30 s, no tools.
  (Same procedure the HR‑200RC ships with; see
  `docs/02-reference-devices.md`.)
- Battery change (variant A): flip cover, swap 4 × AA. ~15 s.
- Battery change (variant B): three M2 screws, one lift‑out cell
  behind a foam pad. ~60 s with a Phillips PH000.
- Firmware update: USB‑C tether to phone or laptop, run OTA from
  the phone app. ~30 s.
