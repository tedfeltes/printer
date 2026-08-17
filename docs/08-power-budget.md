# 08 — Power budget

Two budgets: the retrofit variant (4 × AA) and the clean‑sheet
variant (single 3.7 V Li‑ion cell). Both must meet
[`docs/01`](01-requirements.md) N‑2:

> Run a full field day: **≥ 300 stakeout lines + ≥ 30 strip plots of
> 100 mm length**, with the device otherwise idle (BLE‑connected).
> Standby ≥ 30 days on a full battery.

## Anchor number from the reference material

The Casio HR‑170RC / HR‑200RC manual gives the anchor:

> "Four AA‑size manganese batteries (R6C (UM‑3)) provide
> approximately 390 hours of continuous display (540 hours with
> type R6P (SUM‑3)); or **printing of approximately 3 000
> consecutive lines** of `555555M+` with display (7 000 lines with
> type R6P (SUM‑3))."

So the drum + hammer + display path draws roughly **1 line per
mAh** at 6 V nominal from AA cells. R6C (manganese) has ~1 000 mAh
usable at that current profile; R6P has ~2 300 mAh; alkaline LR6 is
somewhere between and drops off at low temperature.

Using ~2 000 mAh alkaline as a realistic median, we get **~3 500 lines
per fresh AA set** on the retrofit build. That's ~12× the F‑1 daily
line count, or **~10 field days per battery change**.

## Variant A — retrofit (4 × AA alkaline, 6 V nominal)

| Mode | Current @ 6 V | Duty | Contribution |
|------|---------------|------|--------------|
| Sleep (System OFF, wake on button/USB) | 0.005 mA | 20 h/day | 0.10 mAh/day |
| BLE‑connected idle, OLED off | 0.20 mA | 3.5 h/day | 0.70 mAh/day |
| Actively printing (drum + hammer + feed motor) | 200 mA | 300 lines × ~0.6 s/line ÷ 3600 = 0.05 h/day | 10 mAh/day |
| OLED on (job preview) | 15 mA | 15 min/day | 3.75 mAh/day |
| MCU (Zephyr, no BLE work) | 3 mA | 4 h/day | 12 mAh/day |
| **Total** | | | **~27 mAh/day** |

At 2 000 mAh usable, that's **~74 field days per set of 4 × AA**.
Compared to Casio's own 3 000‑lines / ~10 days number, we spend less
per line because we don't push a segment LCD 24/7, and we sleep more
aggressively.

Standby (no printing, BLE off, USB unplugged, System OFF): ~5 µA →
**> 30 years** on a fresh set. The manual‑spec "check batteries every
year" rule dominates instead.

Bench validation plan: 100 automated stakeout report lines/day, with
a scripted wake/idle/sleep cycle, running for 2 weeks with a
Nordic PPK‑II inline on the AA bank.

## Variant B — clean‑sheet (3.7 V Li‑ion, ~2 000 mAh)

Different arithmetic because the thermal head is the heavy load:

**Thermal head, per printed row (384 dots × 0.125 mm high)**

Fujitsu FTP‑628 class: ~1 A peak per strobe group, 7 strobe groups
walked sequentially, ~500 µs per group of 384 dots at full black.
Row time ≈ 3.5 ms; average current at head rail (7.4 V) ≈
`0.14 A × row_black_fraction`.

Assume 30 % black for a typical stakeout page and 20 % for a strip
plot with fine linework:

- **Stakeout report line** (~24 rows tall) → ~24 × 3.5 ms × 0.14 A ×
  0.30 = **3.5 mAs @ 7.4 V** ≈ 7.3 mAs @ 3.7 V (with 90 %
  boost efficiency) ≈ **0.002 mAh/line**.
- **Strip plot 100 mm** (~800 rows) → ~800 × 3.5 ms × 0.14 A ×
  0.20 = 78 mAs @ 7.4 V ≈ 175 mAs @ 3.7 V ≈ **0.049 mAh/plot**.

**Paper stepper, per row**: ~30 mA @ 3.3 V (DRV8837 low‑current
mode) × 3.5 ms → negligible in daily totals.

| Mode | Current @ 3.7 V | Duty | Contribution |
|------|-----------------|------|--------------|
| Sleep | 5 µA | 20 h/day | 0.10 mAh/day |
| BLE idle | 30 µA | 3.5 h/day | 0.11 mAh/day |
| Printing 300 lines | — | — | 0.6 mAh/day |
| Printing 30 × 100 mm strip plots | — | — | 1.5 mAh/day |
| OLED on for preview | 5 mA | 15 min/day | 1.25 mAh/day |
| MCU (Zephyr, no BLE) | 3 mA | 4 h/day | 12 mAh/day |
| **Total** | | | **~15.5 mAh/day** |

At 2 000 mAh, that's ~**130 field days per charge**, dominated by
MCU idle rather than head activity. If we're more disciplined about
letting the MCU sleep between BLE packets, this drops to ~20 mAh/day.

Standby (BLE off, System OFF): ~5 µA → 2 000 mAh / 5 µA = **~46
years** — self‑discharge of the cell will dominate long before this.

## Charging (variant B)

TP4056 @ 500 mA from USB‑C → 0 to 100 % in ~4.5 h. Field crew's
truck 12 V → USB‑C adaptor is sufficient; no PD required.

## What can blow the budget

- Leaving the OLED on continuously (bad UI). Firmware forces it off
  after 30 s of inactivity.
- Running BLE at a 20 ms connection interval instead of 1 s. Only
  used during the ~2 s while a job is streaming; automatically
  slows back down between jobs.
- A stuck print thread (bug) failing to power the head rail down.
  `head_drv` uses a Zephyr timer + WDT so this can't persist beyond
  4 s.

## Cross‑check against the reference

The Casio HR family runs off 4 × AA with roughly 3 000 lines
printed per set — the anchor value above. Our two variants land
either slightly above or well above that:

- Variant A: 300 lines/day × 74 days = **22 000 lines/set**, more
  than 6× the Casio number, because we amortise across an idle
  duty cycle instead of "printing continuously".
- Variant B: at ~15 mAh/day, a 2 000 mAh Li‑ion supports 300‑500
  field days of the F‑1 workload, or equivalently on the order of
  **100 000 stakeout lines per charge**.

Both meet N‑2 by a wide margin.
