# CAMM-1 / PNC series — baud, handshake, Port strings

Research summary for Roland CAMM-1 cutters/plotters (PNC and related),
sourced from official RWD-029 `RDGCAMM1.DCF` / `RDGCAMM1.INF` / `README.TXT`,
cross-checked against PNC-1050 User’s Manual defaults and third-party setup notes
(SignTools, field reports).

## Port string format (installer / DCF)

```text
Port = [<name>],<baud>,<parity>,<databits>,<stop>,<handshake>
```

| Token | Values | Meaning |
|-------|--------|---------|
| name | empty or `COMx` | Preferred port; empty = pick any COM |
| baud | typically `9600` | Bits per second |
| parity | `N` / `O` / `E` | None / Odd / Even |
| databits | `8` | Data bits |
| stop | `1` / `1.5` / `2` | Stop bits |
| handshake | `H` / `X` / other | **Hardware** / Xon/Xoff / None |

Canonical serial default used across the CAMM-1 PNC class:

```text
Port = ,9600,N,8,1,H
```

Decoded: **9600 8-N-1, Hardware (RTS/CTS) flow control**.

## Baud & handshake (serial class)

| Setting | Official default | Notes |
|---------|------------------|-------|
| Baud | **9600** | PNC-1050 manual also lists selectable rates down to 150; driver/DCF always ship 9600 |
| Data | **8** | |
| Parity | **None (N)** | |
| Stop | **1** | |
| Handshake | **Hardware (H)** / panel **HARDWIRE** | RTS/CTS (+ DTR enable path in Windows COMMCONFIG) |
| Xon/Xoff | **Not supported** for RS-232C CAMM-1 in RWD-029 README (explicit for CM-12/24; same Port=`…,H` for all serial PNC models) |
| Panel rotate | **RO-0** | RWD-029 README |

Machine panel should match: serial I/O, **9600**, handshake **HARDWIRE**, COMMAND **Mode 2** for this driver.

## Model → Port string (RWD-029 DCF)

### Serial RS-232C — all use `,9600,N,8,1,H`

| Model | DCF section |
|-------|-------------|
| CAMM-1 CM-12 / CX-12 | `CM12.RPD` |
| CAMM-1 CM-24 / CX-24 | `PNC950.RPD` |
| CAMM-1 CM-300 | `CM300.RPD` |
| CAMM-1 CM-400 | `CM400.RPD` |
| CAMM-1 CM-500 | `PNC1860.RPD` |
| **PNC-900** | `PNC900.RPD` |
| **PNC-910** | `PNC910.RPD` |
| **PNC-950 / PNC-960** | `PNC950.RPD` |
| **PNC-1000** | `PNC1000.RPD` |
| **PNC-1000A** | `PNC1000A.RPD` |
| **PNC-1050** | `PNC1050.RPD` |
| **PNC-1100** | `PNC1100.RPD` |
| **PNC-1200** | `PNC1200.RPD` |
| **PNC-1210** | `PNC1210.RPD` |
| **PNC-1410 / PNC-1410K** | `PNC1410.RPD` |
| **PNC-1600** | `PNC1600.RPD` |
| **PNC-1610** | `PNC1610.RPD` |
| **PNC-1800** | `PNC1800.RPD` |
| **PNC-1850** | `PNC1850.RPD` |
| **PNC-1860** | `PNC1860.RPD` |
| **PNC-1900** | `PNC1900.RPD` |
| **PNC-1910** | `PNC1910.RPD` |

**26 serial models → one Port string.** No per-model baud/handshake variants in RWD-029.

### Parallel / USB-print class — `Port = LPT`

| Model | DCF section |
|-------|-------------|
| Roland CX-300 | `CX300.RPD` |
| Roland CX-400 | `CX400.RPD` |
| Roland CX-500 | `CX500.RPD` |

These are not the PNC-1050 RS-232 path; INF also lists `LPTENUM\` / `USBPRINT\` PnP IDs for CX-300/400/500.

## Cable / flow notes (serial PNC)

- True **RS-232C** levels (not TTL USB-UART).
- Full handshake cable: TX/RX + **RTS/CTS** (+ typically DTR/DSR/GND as required by the machine pinout).
- PNC-1050 machine connector is **DB-25**; host side often USB→DB-9 FTDI + DB-9F→DB-25M.
- Field/setup guides (e.g. SignTools PNC-1050): same **9600 / 8 / None / 1 / Hardware**.
- Some older units are DTE-oriented; a **null-modem** (crossover) adapter may be required depending on the USB-serial adapter wiring — verify TX↔RX and RTS↔CTS pairing if the port opens but the machine never moves.

## Implication for this project

`installer/setup.ini` and `RolandPortString.Pnc1050Default` correctly use:

```text
,9600,N,8,1,H
```

No alternate baud/handshake string is required for PNC-1050 (or any other serial CAMM-1 PNC in RWD-029). Keep Hardware-only policy; do not default to Xon/Xoff.

## Sources

- `assets/roland-rwd-029/RDGCAMM1.DCF` — live `Port =` lines  
- `assets/roland-rwd-029/RDGCAMM1.INF` — same strings (commented `;Port =`)  
- `assets/roland-rwd-029/README.TXT` — Hardware required; Xon/Xoff not supported on serial CAMM-1  
- Roland *PNC-1050 User’s Manual* Ch.4 — factory 9600 8-N-1 HARDWIRE  
- SignTools PNC-1050 setup notes — 9600 8-N-1 Hardware  
