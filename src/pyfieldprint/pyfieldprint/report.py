"""Stakeout-report rendering.

Two backends, one API:

- :func:`render_report_impact`  → plain ASCII text, 24 columns wide, one
  row per point, intended for the Casio HR-200RC drum + hammer engine
  (variant A in ``docs/05-retrofit-hr200rc.md``).

- :func:`render_report_thermal` → 384-dot wide 1-bit :class:`Bitmap`,
  fully rasterised for the 58 mm thermal line-head engine (variant B in
  ``docs/06-cleansheet-thermal.md``).

- :func:`render_stake_tag`      → one-point tag, big font, ready for
  ``ESC/POS`` ``GS ( X 01`` (see ``docs/07-firmware.md``).

Both text and bitmap paths share the same :class:`ReportHeader` so the
job envelope stays consistent with the F-7 audit-trail requirement in
``docs/01-requirements.md``.
"""

from __future__ import annotations

import datetime as _dt
import textwrap
from dataclasses import dataclass, field
from typing import Iterable, Sequence

from .bitmap import (
    DEFAULT_WIDTH_DOTS,
    Bitmap,
    draw_text,
    hline,
    measure_text,
    rect,
    vline,
)
from .stakeout import Point, PointList, iter_lines_for_report


# --- shared header ----------------------------------------------------


@dataclass
class ReportHeader:
    project: str = ""
    operator: str = ""
    job_id: int = 0
    when: _dt.datetime = field(default_factory=_dt.datetime.utcnow)
    device: str = "field-printer"

    def when_str(self) -> str:
        return self.when.strftime("%Y-%m-%d %H:%M")


# --- impact / 24-column ASCII backend ---------------------------------

# Casio HR-200RC drum glyphs are: 0-9, A-Z (subset), + - . , * / = space,
# plus a small handful of symbols. We keep the impact report in a
# conservative ASCII subset.
IMPACT_CHARSET = frozenset(
    " 0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ+-.,*/=:#'\"()"
)
IMPACT_WIDTH = 24  # columns


def _sanitise_impact(s: str) -> str:
    up = s.upper()
    return "".join(c if c in IMPACT_CHARSET else "?" for c in up)


def _fit_impact(cells: Sequence[str], widths: Sequence[int]) -> str:
    assert sum(widths) + (len(widths) - 1) <= IMPACT_WIDTH
    parts = []
    for cell, w in zip(cells, widths):
        s = _sanitise_impact(cell)
        if len(s) > w:
            s = s[:w]
        parts.append(f"{s:<{w}}")
    return " ".join(parts)[:IMPACT_WIDTH]


def render_report_impact(
    points: Iterable[Point],
    header: ReportHeader | None = None,
    sort_by_station: bool = True,
) -> str:
    """Render an impact-column stakeout report as text."""
    h = header or ReportHeader()
    plist = PointList(iter_lines_for_report(points, sort_by_station=sort_by_station))

    lines: list[str] = []
    lines.append(_fit_impact(["FIELD PRINTER", f"J#{h.job_id:05d}"], [14, 8]))
    if h.project:
        lines.append(_fit_impact(["PROJ", h.project], [4, 19]))
    lines.append(_fit_impact(["DATE", h.when_str()], [4, 19]))
    if h.operator:
        lines.append(_fit_impact(["OP", h.operator], [2, 21]))
    lines.append("")

    # Column layout (fits in 24 chars including 3 single-space gutters):
    #   PID(4)  STA(8)  OFF(5)  CF(5)         -> 4+1+8+1+5+1+5 = 25 -> trim
    # Use PID(3) STA(8) OFF(5) CF(5)  -> 3+1+8+1+5+1+5 = 24
    widths = [3, 8, 5, 5]
    lines.append(_fit_impact(["PID", "STA", "OFF", "CF"], widths))
    lines.append("-" * IMPACT_WIDTH)

    for pt in plist:
        cf = (
            f"{pt.cutfill:+.2f}" if pt.cutfill is not None else "-----"
        )
        lines.append(
            _fit_impact(
                [pt.id, pt.format_station() or "--------", pt.format_offset() or "-----", cf],
                widths,
            )
        )

    lines.append("-" * IMPACT_WIDTH)
    lines.append(_fit_impact([f"{len(plist)} STAKES", "END"], [15, 3]))
    lines.append("")  # tear-off
    lines.append("")
    lines.append("")

    return "\n".join(lines) + "\n"


# --- thermal / 384-dot bitmap backend ---------------------------------


def render_report_thermal(
    points: Iterable[Point],
    header: ReportHeader | None = None,
    width_dots: int = DEFAULT_WIDTH_DOTS,
    sort_by_station: bool = True,
) -> Bitmap:
    """Render a stakeout report as a monochrome bitmap for a thermal head."""
    h = header or ReportHeader()
    plist = PointList(iter_lines_for_report(points, sort_by_station=sort_by_station))

    row_h = 22
    header_h = 14 * 5
    body_h = row_h * (len(plist) + 2)  # +header row +total row
    footer_h = 40
    total_h = header_h + body_h + footer_h

    bmp = Bitmap.blank(width_dots, total_h)

    # header block ----------------------------------------------------
    y = 4
    draw_text(bmp, (4, y), "FIELD PRINTER", size=20)
    draw_text(bmp, (width_dots - 4, y), f"J#{h.job_id:05d}", size=20, anchor="rt")
    y += 22
    if h.project:
        draw_text(bmp, (4, y), f"PROJ  {h.project}", size=14)
        y += 16
    draw_text(bmp, (4, y), f"DATE  {h.when_str()}", size=14)
    y += 16
    if h.operator:
        draw_text(bmp, (4, y), f"OP    {h.operator}", size=14)
        y += 16
    hline(bmp, 0, width_dots - 1, y + 2, weight=2)
    y += 8

    # column table ---------------------------------------------------
    #   PID | STA | OFF | Z | CF | DESC
    col_x = [4, 60, 140, 210, 260, 310]
    labels = ["PID", "STA", "OFF", "Z", "CF", "DESC"]
    for x, lbl in zip(col_x, labels):
        draw_text(bmp, (x, y), lbl, size=14)
    y += 18
    hline(bmp, 0, width_dots - 1, y, weight=1)
    y += 4

    for pt in plist:
        cells = [
            pt.id[:4],
            pt.format_station() or "-",
            pt.format_offset() or "-",
            f"{pt.z:.2f}" if pt.z is not None else "-",
            f"{pt.cutfill:+.2f}" if pt.cutfill is not None else "-",
            pt.desc[:10] if pt.desc else "",
        ]
        for x, cell in zip(col_x, cells):
            draw_text(bmp, (x, y), cell, size=14)
        y += row_h

    # footer -----------------------------------------------------
    y += 6
    hline(bmp, 0, width_dots - 1, y, weight=2)
    y += 6
    draw_text(bmp, (4, y), f"{len(plist)} STAKES", size=16)
    draw_text(bmp, (width_dots - 4, y), "END", size=16, anchor="rt")

    return bmp


# --- stake tag ---------------------------------------------------------


def render_stake_tag(
    point: Point,
    header: ReportHeader | None = None,
    width_dots: int = DEFAULT_WIDTH_DOTS,
) -> Bitmap:
    """Render one stake tag: point ID big, station/offset large, CF banded."""
    h = header or ReportHeader()

    tag_h = 240
    bmp = Bitmap.blank(width_dots, tag_h)

    # Big point ID
    draw_text(bmp, (width_dots // 2, 8), f"PT {point.id}", size=48, anchor="mt")

    # Station / offset
    sta = point.format_station() or "-"
    off = point.format_offset() or "-"
    draw_text(bmp, (width_dots // 2, 68), f"STA {sta}", size=28, anchor="mt")
    draw_text(bmp, (width_dots // 2, 104), f"OFF {off}", size=28, anchor="mt")

    if point.cutfill is not None:
        cf = f"CUT {abs(point.cutfill):.2f}" if point.cutfill < 0 else f"FILL {point.cutfill:.2f}"
        # invert a band to make CUT/FILL pop
        rect(bmp, (10, 138, width_dots - 10, 178), weight=2)
        draw_text(bmp, (width_dots // 2, 148), cf, size=28, anchor="mt")

    footer = f"{h.project or ''}  J#{h.job_id:05d}".strip()
    if footer:
        draw_text(bmp, (width_dots // 2, tag_h - 24), footer, size=14, anchor="mt")

    return bmp
