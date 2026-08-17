"""Strip-plot rasterizer.

Takes a DXF file (subset defined in ``docs/09-data-model.md``) and
renders it into a 384-dot-wide monochrome :class:`Bitmap` at a user-
chosen scale. Paper is the Y axis; the drawing's X extent is capped at
the print width (48 mm on the reference thermal head).
"""

from __future__ import annotations

import math
from dataclasses import dataclass
from typing import Iterable

from .bitmap import (
    DEFAULT_DPMM,
    DEFAULT_WIDTH_DOTS,
    Bitmap,
    dashed_line,
    dot,
    draw_text,
    hline,
    line,
    rect,
)


@dataclass
class PlotOpts:
    width_dots: int = DEFAULT_WIDTH_DOTS
    dpmm: float = DEFAULT_DPMM  # dots per mm on the paper
    scale: float = 200.0        # drawing units per printed mm (e.g. 1"=20' → 240)
    margin_mm: float = 2.0
    header_mm: float = 12.0
    footer_mm: float = 8.0
    orient: str = "north_up"    # "north_up" or "station_forward"
    project: str = ""
    job_id: int = 0
    scale_label: str = ""       # e.g. "1\"=20'"


def _load_dxf_entities(path):
    import ezdxf

    doc = ezdxf.readfile(str(path))
    msp = doc.modelspace()
    for e in msp:
        yield e


def _entity_bounds(entities) -> tuple[float, float, float, float]:
    xs, ys = [], []
    for e in entities:
        et = e.dxftype()
        if et == "LINE":
            xs.extend([e.dxf.start.x, e.dxf.end.x])
            ys.extend([e.dxf.start.y, e.dxf.end.y])
        elif et == "LWPOLYLINE":
            for pt in e.get_points("xy"):
                xs.append(pt[0])
                ys.append(pt[1])
        elif et == "POLYLINE":
            for v in e.vertices:
                xs.append(v.dxf.location.x)
                ys.append(v.dxf.location.y)
        elif et == "POINT":
            xs.append(e.dxf.location.x)
            ys.append(e.dxf.location.y)
        elif et == "CIRCLE":
            c = e.dxf.center
            r = e.dxf.radius
            xs.extend([c.x - r, c.x + r])
            ys.extend([c.y - r, c.y + r])
        elif et == "ARC":
            c = e.dxf.center
            r = e.dxf.radius
            xs.extend([c.x - r, c.x + r])
            ys.extend([c.y - r, c.y + r])
        elif et == "TEXT":
            xs.append(e.dxf.insert.x)
            ys.append(e.dxf.insert.y)
    if not xs or not ys:
        return (0.0, 0.0, 0.0, 0.0)
    return (min(xs), min(ys), max(xs), max(ys))


def render_strip_plot(
    dxf_path,
    opts: PlotOpts | None = None,
) -> Bitmap:
    """Rasterize a DXF file to a 58 mm strip plot."""
    o = opts or PlotOpts()

    entities = list(_load_dxf_entities(dxf_path))
    if not entities:
        # Return a small placeholder so callers always get a valid bitmap.
        bmp = Bitmap.blank(o.width_dots, int(20 * o.dpmm))
        draw_text(bmp, (o.width_dots // 2, 30), "EMPTY DXF", size=20, anchor="mt")
        return bmp

    minx, miny, maxx, maxy = _entity_bounds(entities)
    dw = maxx - minx or 1.0
    dh = maxy - miny or 1.0

    # Fit drawing X into (width - 2*margin), scale is fixed by opts.scale.
    print_w_mm = o.width_dots / o.dpmm
    usable_w_mm = print_w_mm - 2 * o.margin_mm
    usable_w_units = usable_w_mm * o.scale

    if o.orient == "north_up":
        # X of paper == east (drawing X); Y of paper == north-flipped drawing Y
        drawing_x_span = dw
        drawing_y_span = dh
    else:
        # station_forward: rotate 90° so drawing X becomes paper Y.
        drawing_x_span = dh
        drawing_y_span = dw

    # If the drawing is wider than the strip supports at this scale, scale
    # down uniformly.
    fit_scale = o.scale
    if drawing_x_span > usable_w_units:
        fit_scale = drawing_x_span / usable_w_mm
    plot_h_mm = drawing_y_span / fit_scale + 2 * o.margin_mm
    total_h_mm = o.header_mm + plot_h_mm + o.footer_mm
    total_h_dots = int(total_h_mm * o.dpmm)

    bmp = Bitmap.blank(o.width_dots, total_h_dots)

    # ---- header band ----
    header_h_dots = int(o.header_mm * o.dpmm)
    draw_text(
        bmp,
        (4, 4),
        f"{o.scale_label or f'1mm={fit_scale:.0f}u'}",
        size=14,
    )
    if o.orient == "north_up":
        # ASCII-only glyph so any bitmap font can render it.
        draw_text(bmp, (o.width_dots // 2, 4), "N->", size=14, anchor="mt")
    draw_text(
        bmp,
        (o.width_dots - 4, 4),
        f"{o.project}  J#{o.job_id:05d}".strip(),
        size=14,
        anchor="rt",
    )
    hline(bmp, 0, o.width_dots - 1, header_h_dots - 2, weight=1)

    # ---- footer band ----
    footer_h_dots = int(o.footer_mm * o.dpmm)
    hline(bmp, 0, o.width_dots - 1, total_h_dots - footer_h_dots + 1, weight=1)

    # ---- coordinate transform: drawing → paper dots ----
    plot_top_dots = header_h_dots + int(o.margin_mm * o.dpmm)

    def to_paper(x: float, y: float) -> tuple[int, int]:
        if o.orient == "north_up":
            # X: east; Y: north (flipped vertically so north-up prints upward).
            px_mm = (x - minx) / fit_scale + o.margin_mm
            py_mm = (maxy - y) / fit_scale + o.margin_mm
        else:
            # station_forward: rotate 90° CCW so drawing X is paper Y.
            px_mm = (y - miny) / fit_scale + o.margin_mm
            py_mm = (x - minx) / fit_scale + o.margin_mm
        return (
            int(round(px_mm * o.dpmm)),
            int(round(plot_top_dots + (py_mm - o.margin_mm) * o.dpmm)),
        )

    # ---- geometry ----
    for e in entities:
        et = e.dxftype()
        if et == "LINE":
            x0, y0 = to_paper(e.dxf.start.x, e.dxf.start.y)
            x1, y1 = to_paper(e.dxf.end.x, e.dxf.end.y)
            line(bmp, x0, y0, x1, y1)
        elif et == "LWPOLYLINE":
            pts = list(e.get_points("xy"))
            for a, b in zip(pts, pts[1:]):
                x0, y0 = to_paper(a[0], a[1])
                x1, y1 = to_paper(b[0], b[1])
                line(bmp, x0, y0, x1, y1)
            if e.closed and len(pts) >= 3:
                x0, y0 = to_paper(pts[-1][0], pts[-1][1])
                x1, y1 = to_paper(pts[0][0], pts[0][1])
                line(bmp, x0, y0, x1, y1)
        elif et == "POLYLINE":
            verts = [v.dxf.location for v in e.vertices]
            for a, b in zip(verts, verts[1:]):
                x0, y0 = to_paper(a.x, a.y)
                x1, y1 = to_paper(b.x, b.y)
                line(bmp, x0, y0, x1, y1)
        elif et == "POINT":
            x, y = to_paper(e.dxf.location.x, e.dxf.location.y)
            dot(bmp, x, y)
            dot(bmp, x - 1, y)
            dot(bmp, x + 1, y)
            dot(bmp, x, y - 1)
            dot(bmp, x, y + 1)
        elif et in ("CIRCLE", "ARC"):
            _rasterise_arc(bmp, e, to_paper, et == "ARC")
        elif et == "TEXT":
            x, y = to_paper(e.dxf.insert.x, e.dxf.insert.y)
            draw_text(bmp, (x, y), str(e.dxf.text), size=12)

    # ---- scale bar (in the footer) ----
    _draw_scale_bar(bmp, total_h_dots - footer_h_dots + 4, fit_scale, o)
    return bmp


def _rasterise_arc(bmp, e, to_paper, is_arc: bool) -> None:
    c = e.dxf.center
    r = e.dxf.radius
    if is_arc:
        a0 = math.radians(e.dxf.start_angle)
        a1 = math.radians(e.dxf.end_angle)
        if a1 < a0:
            a1 += 2 * math.pi
    else:
        a0, a1 = 0.0, 2 * math.pi
    steps = max(24, int((a1 - a0) * r))
    prev = None
    for i in range(steps + 1):
        t = a0 + (a1 - a0) * i / steps
        x = c.x + r * math.cos(t)
        y = c.y + r * math.sin(t)
        px, py = to_paper(x, y)
        if prev is not None:
            line(bmp, prev[0], prev[1], px, py)
        prev = (px, py)


def _draw_scale_bar(bmp: Bitmap, y_top: int, fit_scale: float, o: PlotOpts) -> None:
    """Draw a scale bar in the footer band."""
    # 20 mm of paper corresponds to 20 * fit_scale drawing units.
    bar_len_mm = 20
    bar_len_dots = int(bar_len_mm * o.dpmm)
    x0 = 8
    y_mid = y_top + 12
    hline(bmp, x0, x0 + bar_len_dots, y_mid, weight=2)
    # tick marks every 5 mm
    for i in range(0, bar_len_mm + 1, 5):
        xt = x0 + int(i * o.dpmm)
        hline(bmp, xt, xt, y_mid - 4, weight=1)
        hline(bmp, xt, xt, y_mid + 4, weight=1)
    draw_text(
        bmp,
        (x0 + bar_len_dots + 6, y_mid - 6),
        f"{bar_len_mm}mm = {int(bar_len_mm * fit_scale)}u",
        size=12,
    )
