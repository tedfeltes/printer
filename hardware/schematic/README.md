# hardware/schematic/

KiCad projects land here at M3 (see
[`../../docs/12-roadmap-and-open-questions.md`](../../docs/12-roadmap-and-open-questions.md)).
Two boards planned:

- `hr200rc-retrofit-pcb/` — the drop-in replacement for the Casio
  HR-200RC calculator PCB (variant A).
- `thermal-portable-pcb/`  — the clean-sheet PCB with 58 mm thermal
  head, boost, and BLE (variant B).

Both share a common sub-schematic for the nRF52840 module, the USB-C
front-end, and the Li-ion charger; those live in `common/`.
