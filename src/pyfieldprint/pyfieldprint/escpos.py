"""Minimal ESC/POS bytestream writer.

Only the subset called out in ``docs/07-firmware.md`` — enough to send a
report or a bitmap to any 58 mm POS thermal printer or the field-printer
firmware (which parses the same subset). See that doc for the full list.
"""

from __future__ import annotations

from typing import Iterable

from .bitmap import Bitmap


ESC = b"\x1b"
GS = b"\x1d"
LF = b"\x0a"
CR = b"\x0d"


def cmd_init() -> bytes:
    return ESC + b"@"


def cmd_feed_lines(n: int) -> bytes:
    n = max(0, min(255, n))
    return ESC + b"d" + bytes([n])


def cmd_feed_dots(n: int) -> bytes:
    n = max(0, min(255, n))
    return ESC + b"J" + bytes([n])


def cmd_cut(full: bool = False) -> bytes:
    """Auto-cutter command (falls through to feed+tear if not fitted)."""
    return GS + b"V" + bytes([0 if full else 1])


def cmd_bitmap(bmp: Bitmap) -> bytes:
    """`GS v 0` raster bit image."""
    width_bytes = (bmp.width + 7) // 8
    height = bmp.height
    xL = width_bytes & 0xFF
    xH = (width_bytes >> 8) & 0xFF
    yL = height & 0xFF
    yH = (height >> 8) & 0xFF
    header = GS + b"v0\x00" + bytes([xL, xH, yL, yH])
    return header + bmp.to_bytes_esc_pos()


def cmd_text(s: str, encoding: str = "cp437") -> bytes:
    return s.encode(encoding, errors="replace")


def line(s: str) -> bytes:
    return cmd_text(s) + LF


def escpos_report_thermal(bmp: Bitmap, feed_lines_after: int = 4, cut: bool = True) -> bytes:
    """Full print job: init, raster, feed, cut."""
    out = bytearray()
    out += cmd_init()
    out += cmd_bitmap(bmp)
    out += cmd_feed_lines(feed_lines_after)
    if cut:
        out += cmd_cut(full=False)
    return bytes(out)


def escpos_report_impact(text: str, feed_lines_after: int = 4) -> bytes:
    """Impact-column text as an ESC/POS bytestream (no bitmap)."""
    out = bytearray()
    out += cmd_init()
    for row in text.splitlines():
        out += line(row)
    out += cmd_feed_lines(feed_lines_after)
    return bytes(out)
