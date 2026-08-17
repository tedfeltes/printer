# Wire protocol

The device accepts ESC/POS. The subset supported and the custom
`GS ( X` extensions are enumerated here. See
[`../../docs/07-firmware.md`](../../docs/07-firmware.md) for how the
parser fits into the firmware.

## Stock ESC/POS subset

| Bytes | Command | Notes |
|-------|---------|-------|
| `1B 40`                    | `ESC @` — init | Resets attributes; does not clear job queue. |
| `0A`                       | LF | Newline. |
| `0D`                       | CR | Ignored on the thermal variant; carriage return on the impact variant. |
| `09`                       | HT | Advance to next tab stop; tab stops fixed at 8‑column intervals. |
| `1B 4A n`                  | `ESC J n` | Feed `n` motor dots. |
| `1B 64 n`                  | `ESC d n` | Feed `n` text lines. |
| `1B 21 n`                  | `ESC ! n` | Attributes: bit 0 = double‑width, bit 4 = double‑height, bit 7 = underline. |
| `1B 74 n`                  | `ESC t n` | Character table select (0 = CP437, 16 = CP1252). |
| `1D 56 m`                  | `GS V m` | Cut: m=0 full, m=1 partial. Falls through to `ESC d 4` on the retrofit variant. |
| `1D 76 30 m xL xH yL yH d…` | `GS v 0 …` | Raster bit image. `m` reserved (0). Width and height in bytes / rows respectively. |
| `1D 28 6B …`               | `GS ( k`  | QR code (subset of the POS spec).|

## Custom `GS ( X` extensions

All framed as `1D 28 58 pL pH opcode payload…` where `pL|pH` is the
payload length (little‑endian) including the opcode byte.

| Opcode | Name | Payload | Behaviour |
|:------:|------|---------|-----------|
| `0x01` | `STAKE_TAG` | UTF‑8 lines separated by `0x1E` (record separator). First line = big point ID, second = STA, third = OFF, fourth = CUT/FILL, fifth = footer. | Renders as a big‑font single‑stake tag and feeds enough paper to cross the auto‑cutter, then cuts. |
| `0x02` | `STRIP_PLOT_HEADER` | 4 uint16 LE: scale numerator, scale denominator, orient (0=NUP, 1=SFWD), header height dots. | Emits the top‑of‑strip‑plot banner (scale bar, north/station indicator, project + job id). The subsequent `GS v 0` raster is the plot body. |
| `0x03` | `CANCEL` | none | Aborts the current job; feeds 20 mm; prints `--CANCELLED--`. |
| `0x04` | `JOB_HEADER` | JSON blob, ≤ 200 bytes | Stored to flash as the job envelope; not printed. Contains project, operator, hash, etc. |
| `0x05` | `STATUS_REQ` | none | Device responds on the same transport with a JSON status blob: `battery_mv`, `head_c10`, `paper_out`, `jobs_queued`. |

## Response bytes

Only `STATUS_REQ` produces a response. The device transmits (on the
same BLE/USB stream) `1D 28 58 pL pH 0x85 <json…>`, i.e. the same
custom framing echoed with opcode | 0x80.
