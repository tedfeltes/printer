# PNC-1050 Communication Protocol

**Authoritative sources:**

- Roland DG Corporation — *Model PNC-1050 User's Manual*, Chapter 4
- Roland RWD-029 package text (`assets/roland-rwd-029/`) — see [ROLAND-RWD-029.md](ROLAND-RWD-029.md)

Do not invent commands. Every emitted mnemonic is listed in the manual.

## Physical interface

- Connector: RS-232C (DB-25 on machine; use true RS-232C USB adapter — **not TTL**)
- Factory / RWD-029 defaults: **9600 baud, 8 data bits, no parity, 1 stop bit, Hardware handshake** (`Port = ,9600,N,8,1,H`)
- Baud options: 150–9600
- Handshake: **Hardware (RTS/CTS / DTR) required** for this serial CAMM-1 class. RWD-029 README: Xon/Xoff is **not** supported on RS-232C CAMM-1 connections.
- Typical I/O buffer: 1024 bytes (`ESC.L`)
- Panel rotation: keep **RO-0** (RWD-029 README)

### Serial pinout (machine side, from manual §4.2)

| Pin | Signal |
|-----|--------|
| 1 | FG |
| 2 | TXD |
| 3 | RXD |
| 4 | RTS |
| 5 | CTS |
| 6 | DSR |
| 7 | SG |
| 20 | DTR |

## Coordinate units

- Software resolution: **0.025 mm/step** (40 units per mm; RPD `*DefaultResolution: 1016dpi`)
- Hardware micro-step: 0.003125 mm/step
- Max area: **335 mm × 24998 mm**
- Official Roland default page: **335 × 1600 mm** (`*HWMargins: 0 0 0 0`)

## CAMM-GL III Mode 2 (primary)

Used by this driver (`CammGlMode=Mode2`):

| Cmd | Purpose |
|-----|---------|
| `IN;` | Initialize |
| `PA;` / `PA x,y…;` | Absolute mode / move |
| `PU;` / `PU x,y…;` | Tool up |
| `PD;` / `PD x,y…;` | Tool down |
| `SP n;` | Select pen (panel P-CHANGE = EFFECT for operator swap) |
| `VS v;` | Velocity cm/s (1–20) |
| `CI r(,d);` | Circle |
| `AA x,y,sweep(,d);` | Arc absolute |
| `IP …;` | Input P1/P2 |
| `IW …;` | Input window |
| `SC …;` | Scaling |
| `!PG n;` | Page feed |

Mode 1 one-letter instructions exist (`H`, `D`, `M`, …) but are not the default encoding path.

## Device control (RS-232)

Format: `ESC` `.` `<letter>` …

| Cmd | Purpose |
|-----|---------|
| `ESC.B` | Remaining buffer capacity |
| `ESC.O` | Buffer/pause status |
| `ESC.E` | RS-232 error code |
| `ESC.L` | I/O buffer size |
| `ESC.K` | Abort CAMM-GL / clear buffer |
| `ESC.@0;1:` | Enable hardware handshake via DTR |

## Plotting with pens

Panel tool selection: choose pen numbers **1–8** (not CUTTER) for paper plotting. Soft landing and smoothing are machine-side features.

## References in code

- `PNC1050.CammGl3.CommandReference`
- `PNC1050.CammGl3.CammGl3Encoder`
- `PNC1050.CammGl3.DeviceControlProtocol`
