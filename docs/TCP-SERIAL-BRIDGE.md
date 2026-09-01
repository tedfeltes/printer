# Network / TCP↔serial bridge

For offices where the PNC-1050 USB–RS-232 adapter cannot sit on every plotting PC,
use **raw TCP** to a machine (or commercial serial device server) that owns the COM port.

```
Civil 3D PC ──TcpRaw──► office LAN ──► [bridge host] ──RS-232──► PNC-1050
                              ▲
                              │
                    PNC1050.TcpSerialBridge
                    (or 3rd-party serial device server)
```

## Modes

| `serial.transport` | Meaning |
|--------------------|---------|
| `LocalSerial` | Direct COM on this PC (default) |
| `TcpRaw` | Connect to `tcpHost:tcpPort` and send paced CAMM-GL bytes (no Telnet/RFC2217) |

Baud / 8-N-1 / **Hardware** flow still matter on the **COM side** of the bridge (or device-server config). TcpRaw only carries the byte stream.

## Option A — Our bridge (recommended with this package)

On the PC that has the USB–RS-232 adapter:

```powershell
PNC1050.TcpSerialBridge --listen 0.0.0.0:9100 --port COM5 --baud 9600 --flow Hardware
```

On each plotting PC (Control Panel → Communication):

- Transport: **TcpRaw**
- TCP Host: bridge PC hostname or IP
- TCP Port: **9100**
- Baud/Flow: still set to 9600 / Hardware (documented for the remote COM; applied by the bridge)

Test Connection, Save, run Spooler as usual.

## Option B — Commercial serial device server

Any **raw TCP socket → RS-232** server (not Centronics parallel) works if:

1. Server COM settings = **9600 8-N-1 Hardware (RTS/CTS)**
2. You know the raw TCP port (often 4001 / 5001 / 9100 — check the vendor)
3. Plotting PC uses **TcpRaw** to that host:port

Do **not** use Ethernet→Centronics parallel print servers for this workflow.

## Firewall

Allow inbound TCP on the bridge listen port (e.g. 9100) from plotting PCs only.

## Security note

Raw TCP has no authentication. Prefer a locked-down VLAN / host firewall allow-list in office environments.
