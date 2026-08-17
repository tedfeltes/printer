"""1-bit bitmap primitives on top of Pillow.

The field printer sees the world as a 384-dot wide, 1-bit-per-pixel
raster. Every image we build for the print engine goes through this
module so that we have one place to enforce the width, packing order,
and (eventually) the thermal-history compensation input format.
"""

from __future__ import annotations

from dataclasses import dataclass
from typing import Iterable, Optional

from PIL import Image, ImageDraw, ImageFont


# Nominal geometry for the reference 58 mm thermal head.
# Datasheets: Fujitsu FTP-628MCL / SII LTPA245 / APS ELM205.
# 384 dots across a 48 mm print window, 8 dots/mm (203 dpi).
DEFAULT_WIDTH_DOTS = 384
DEFAULT_DPMM = 8.0


@dataclass
class Bitmap:
    """1-bit bitmap; 1 = ink (black), 0 = paper.

    Backed by a Pillow ``Image`` in mode ``"1"`` for simplicity so any
    Pillow drawing primitive can be applied.
    """

    img: Image.Image

    @classmethod
    def blank(cls, width: int, height: int) -> "Bitmap":
        return cls(Image.new("1", (width, height), color=1))  # 1 = white

    @property
    def width(self) -> int:
        return self.img.width

    @property
    def height(self) -> int:
        return self.img.height

    def draw(self) -> ImageDraw.ImageDraw:
        return ImageDraw.Draw(self.img)

    def paste(self, other: "Bitmap", box: tuple[int, int]) -> None:
        self.img.paste(other.img, box)

    def to_png(self, path) -> None:
        # Save as 1-bit greyscale so the file is small and the intent is
        # obvious.
        self.img.save(path, format="PNG", optimize=True)

    def to_bytes_esc_pos(self) -> bytes:
        """Pack the bitmap into ESC/POS `GS v 0` raster format.

        Each row is packed MSB-first, 8 pixels per byte; 0 = paper,
        1 = ink. That matches both the ESC/POS convention and the
        Fujitsu / SII / APS thermal head shift-register conventions.
        """
        # Pillow mode "1" packs the row already but stores 0 = black,
        # 255 = white. We invert here.
        w, h = self.img.size
        row_bytes = (w + 7) // 8
        raw = self.img.tobytes()  # width padded to bytes
        # The tobytes() output is already MSB-first for mode "1"; invert bits.
        out = bytearray(len(raw))
        for i, b in enumerate(raw):
            out[i] = (~b) & 0xFF
        return bytes(out)

    @classmethod
    def from_pgm(cls, path) -> "Bitmap":
        """Load a P4/P5 PGM (portable graymap) as a 1-bit bitmap."""
        img = Image.open(path).convert("1")
        return cls(img)


def _load_font(size: int) -> ImageFont.ImageFont:
    """Return a monospace-looking bitmap font.

    Uses the Pillow default font as a base, upscaled with nearest-
    neighbour so we stay pixel-perfect.
    """
    return ImageFont.load_default(size=size) if hasattr(
        ImageFont, "load_default"
    ) else ImageFont.load_default()


def measure_text(text: str, size: int) -> tuple[int, int]:
    font = _load_font(size)
    dummy = Image.new("1", (1, 1))
    d = ImageDraw.Draw(dummy)
    try:
        l, t, r, b = d.textbbox((0, 0), text, font=font)
        return (r - l, b - t)
    except AttributeError:
        w, h = d.textsize(text, font=font)  # type: ignore[attr-defined]
        return (w, h)


def draw_text(
    bmp: Bitmap,
    xy: tuple[int, int],
    text: str,
    size: int,
    anchor: str = "lt",
) -> tuple[int, int]:
    """Draw text; return the (width, height) of the drawn text."""
    font = _load_font(size)
    d = bmp.draw()
    try:
        d.text(xy, text, font=font, fill=0, anchor=anchor)
    except (TypeError, ValueError):
        # Old Pillow: no anchor arg. Compute anchoring by hand.
        w, h = measure_text(text, size)
        x, y = xy
        if "m" in anchor:
            x -= w // 2
        elif "r" in anchor:
            x -= w
        if "m" in anchor:
            y -= h // 2
        elif "b" in anchor:
            y -= h
        d.text((x, y), text, font=font, fill=0)
    return measure_text(text, size)


def hline(bmp: Bitmap, x0: int, x1: int, y: int, weight: int = 1) -> None:
    d = bmp.draw()
    d.rectangle((x0, y, x1, y + weight - 1), fill=0)


def vline(bmp: Bitmap, x: int, y0: int, y1: int, weight: int = 1) -> None:
    d = bmp.draw()
    d.rectangle((x, y0, x + weight - 1, y1), fill=0)


def rect(bmp: Bitmap, xy: tuple[int, int, int, int], weight: int = 1) -> None:
    x0, y0, x1, y1 = xy
    hline(bmp, x0, x1, y0, weight)
    hline(bmp, x0, x1, y1 - weight + 1, weight)
    vline(bmp, x0, y0, y1, weight)
    vline(bmp, x1 - weight + 1, y0, y1, weight)


def dot(bmp: Bitmap, x: int, y: int) -> None:
    if 0 <= x < bmp.width and 0 <= y < bmp.height:
        bmp.img.putpixel((x, y), 0)


def line(bmp: Bitmap, x0: int, y0: int, x1: int, y1: int) -> None:
    """Bresenham line, clipped to the bitmap."""
    dx = abs(x1 - x0)
    dy = -abs(y1 - y0)
    sx = 1 if x0 < x1 else -1
    sy = 1 if y0 < y1 else -1
    err = dx + dy
    x, y = x0, y0
    while True:
        dot(bmp, x, y)
        if x == x1 and y == y1:
            break
        e2 = 2 * err
        if e2 >= dy:
            err += dy
            x += sx
        if e2 <= dx:
            err += dx
            y += sy


def dashed_line(
    bmp: Bitmap,
    x0: int,
    y0: int,
    x1: int,
    y1: int,
    dash: int = 4,
    gap: int = 3,
) -> None:
    """Bresenham line with a repeating dash pattern."""
    dx = abs(x1 - x0)
    dy = -abs(y1 - y0)
    sx = 1 if x0 < x1 else -1
    sy = 1 if y0 < y1 else -1
    err = dx + dy
    x, y = x0, y0
    n = 0
    period = dash + gap
    while True:
        if n % period < dash:
            dot(bmp, x, y)
        n += 1
        if x == x1 and y == y1:
            break
        e2 = 2 * err
        if e2 >= dy:
            err += dy
            x += sx
        if e2 <= dx:
            err += dx
            y += sy
