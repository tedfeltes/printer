# 07 — Firmware architecture

Common to both variants. Reference implementation skeleton is in
`firmware/reference-mcu/`.

## Runtime

- **RTOS**: Zephyr (nRF Connect SDK). Uses the built‑in BLE and USB
  stacks, so we don't reinvent them.
- **Log**: Zephyr RTT / UART @ 115200. Disabled in production builds.
- **Update**: MCUBoot + serial recovery over USB‑CDC; over‑the‑air
  update from the phone app via BLE SMP.

## Threads

| Thread | Prio | Purpose |
|--------|:----:|---------|
| `ble_svc`   | 6 | NUS RX ring buffer → parser input |
| `usb_svc`   | 6 | USB‑CDC RX → parser input; TX for status |
| `parser`    | 5 | ESC/POS command stream → job objects |
| `scheduler` | 4 | Job queue; wakes `head_drv` and `paper_drv` |
| `head_drv`  | 3 | Bit‑bang / SPI to print head; enforces strobe timing |
| `paper_drv` | 3 | Paper stepper microstep pulses |
| `power_mgr` | 7 | Battery ADC, thermistor ADC, sleep/wake |
| `ui`        | 8 | OLED redraw, button debounce |

`head_drv` and `paper_drv` are pinned to the same thread pool so the
scheduler can guarantee "one row printed = one microstep advanced"
ordering with no context switch in the middle.

## Message flow

```
BLE / USB byte  ─▶ parser
parser         ─▶ scheduler.enqueue(job)
scheduler      ─▶ preview (OLED)  ─▶ wait for user confirm
                                      │
                                      ▼
scheduler      ─▶ head_drv.begin(job)
                  head_drv → paper_drv.tick() per row
                  head_drv → power_mgr.sample_thermistor() per band
                  head_drv → scheduler.done()
scheduler      ─▶ status back on BLE/USB
```

## ESC/POS subset supported

Enough of ESC/POS 2.0 to keep every existing driver happy:

- `ESC @` (init)
- `LF`, `CR`, `HT`
- `ESC J n` (feed n dots)
- `ESC d n` (feed n lines)
- `GS V m` (cut; falls through to `feed + tear` if no cutter fitted)
- `GS v 0` (print raster bitmap, our primary graphics path)
- `ESC ! n` (attributes: bold, double‑width, double‑height, underline)
- `ESC t n` (character table select)
- `GS ( L` (QR code)

Custom extensions (opcode prefix `GS ( X`):

- `X01 STAKE_TAG` — one‑shot large‑font point summary + cut.
- `X02 STRIP_PLOT_HEADER` — north arrow, scale bar, station labels
  for a subsequent `GS v 0` raster.
- `X03 CANCEL` — abort current job, feed 20 mm, print a `--CANCELLED--`
  footer.

The rationale for staying inside ESC/POS is
[`docs/01`](01-requirements.md) I‑1: field data collectors already
speak it to POS printers.

## L1 driver API

`printhead.h` exposes to the scheduler:

```c
typedef struct printhead_ctx_s printhead_ctx_t;

/* Bring up the head. Blocks until the driver is initialised. */
int printhead_init(printhead_ctx_t *ctx);

/* Print one row of `len` bytes (bit-packed, MSB=leftmost dot). */
int printhead_row(printhead_ctx_t *ctx, const uint8_t *row, size_t len);

/* Advance paper by n microsteps (variant-specific mm/microstep). */
int printhead_feed(printhead_ctx_t *ctx, uint32_t microsteps);

/* Query head temperature in °C×10, from the on-head thermistor. */
int printhead_thermistor_c10(printhead_ctx_t *ctx, int16_t *out);

/* Cut paper if a cutter is fitted (variant B only). */
int printhead_cut(printhead_ctx_t *ctx);

/* Power the head down between jobs. */
void printhead_suspend(printhead_ctx_t *ctx);
```

Two implementations behind this API:

- `printhead_ftp628.c` — Fujitsu FTP‑628MCL family (clean sheet).
- `printhead_hr200rc.c` — Casio drum + hammer (retrofit).

They share nothing except this header. See
`firmware/reference-mcu/printhead.h`.

## Thermal history compensation (clean‑sheet only)

Dot energy = target_energy × f(head_temp, previous_row_dot_pattern).

The reference implementation uses the "3‑row IIR" scheme common in
POS printer firmware:

```
E_dot[r][c] = E0
              × k_temp(T_head)
              × (1 - α · was_hot[r-1][c] - β · was_hot[r-2][c] - γ · was_hot[r-3][c])
```

with `α=0.30, β=0.15, γ=0.05` as starting values. The physical
constants (`E0`, `k_temp`) are read from a compile‑time table keyed
by the head part number; expect to re‑tune after a first paper
sample. This is the loop we validate on the bench with a print‑
quality target of "no dropped dots across 500 mm of continuous
black bar at 20 °C".

## Power management

- **Idle w/o BLE**: `k_msleep(50)` in every service thread; `System
  ON, low power, RAM retention`. ~5 µA.
- **BLE connected, no work**: LFCLK RC oscillator + 1 s conn
  interval + Zephyr tickless. ~15 µA average.
- **Printing**: 3.3 V rail at ~80 mA average, head rail at 1–2 A
  peak, 0.4 A average. Detailed in [`docs/08`](08-power-budget.md).
- **Storage / off**: `System OFF`, wake on USB‑C VBUS or POWER
  button. ~1.5 µA.

## Watchdog

- Zephyr TASK_WDT for every service thread; kick required every 2 s.
- HW WDT at 4 s as a backstop.
- Any WDT reset writes a small crash record to the last flash sector
  and reboots to a "safe mode" that only serves BLE + firmware update.
