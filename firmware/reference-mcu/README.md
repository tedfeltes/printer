# Reference MCU firmware skeleton

This directory holds a **skeleton**, not a build. It exists to make the
firmware architecture in [`../../docs/07-firmware.md`](../../docs/07-firmware.md)
concrete: the L1 driver API (`printhead.h`), one implementation per
print engine (`printhead_ftp628.c` for the clean-sheet thermal head,
`printhead_hr200rc.c` for the Casio retrofit), and a minimal ESC/POS
parser stub (`escpos_parser.[ch]`).

## What's here

| File | Purpose |
|------|---------|
| `printhead.h`          | The L1 driver API shared by both variants (see docs/07). |
| `printhead_ftp628.c`   | Clean-sheet variant: Fujitsu FTP-628MCL family driver skeleton. |
| `printhead_hr200rc.c`  | Retrofit variant: Casio HR-200RC drum + hammer driver skeleton. |
| `escpos_parser.h`      | Minimal ESC/POS command stream parser. |
| `escpos_parser.c`      | Same. |
| `protocol.md`          | The `GS ( X` custom extensions supported on top of stock ESC/POS. |

## What is deliberately not here

- **A build system.** No Zephyr manifest, no `west.yml`, no
  `CMakeLists.txt`. This is because the timing constants that drive
  every strobe pulse depend on the specific print head part number
  you buy at M1 (see `docs/12-roadmap-and-open-questions.md`), and
  hard-coding a working set here would give a false sense that the
  firmware has been validated. Any Zephyr project that pulls these
  files as an out-of-tree module will build them; that is a task for
  bring-up.

- **Any register-level driver code for the nRF52840.** Zephyr already
  provides these — `<drivers/spi.h>`, `<drivers/gpio.h>`,
  `<drivers/pwm.h>`, `<drivers/adc.h>`. The point of this skeleton is
  to show how the L1 API sits on top of those, not to reinvent them.

- **Verified thermal-history compensation constants.** The
  `TH_ALPHA` / `TH_BETA` / `TH_GAMMA` constants and the per-head
  `E0` value are placeholders. Set them from the head vendor's
  application note, then tune on a print-quality bench.

Every place these apply, the code is marked with

```c
/* TODO(printhead-tune): ... verify against the chosen head's datasheet ... */
```

so a grep can find them.
