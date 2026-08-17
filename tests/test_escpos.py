from pathlib import Path

from pyfieldprint import load_points_csv
from pyfieldprint.bitmap import Bitmap
from pyfieldprint.escpos import (
    cmd_bitmap,
    cmd_cut,
    cmd_feed_lines,
    cmd_init,
    escpos_report_impact,
    escpos_report_thermal,
)
from pyfieldprint.report import render_report_impact, render_report_thermal


SAMPLES = Path(__file__).parent.parent / "samples"


def test_init_and_feed_and_cut_bytes() -> None:
    assert cmd_init() == b"\x1b@"
    assert cmd_feed_lines(4) == b"\x1bd\x04"
    assert cmd_cut(full=False) == b"\x1dV\x01"
    assert cmd_cut(full=True) == b"\x1dV\x00"


def test_bitmap_header_shape() -> None:
    bmp = Bitmap.blank(384, 24)
    data = cmd_bitmap(bmp)
    # GS v 0 m xL xH yL yH ...
    assert data[:4] == b"\x1dv0\x00"
    # width=384 → 48 bytes → xL=48, xH=0
    assert data[4:6] == bytes([48, 0])
    # height=24 → yL=24
    assert data[6:8] == bytes([24, 0])
    assert len(data) == 8 + 48 * 24


def test_escpos_report_impact_wraps_text_with_init_and_feed() -> None:
    pts = load_points_csv(SAMPLES / "points.csv")
    text = render_report_impact(pts)
    data = escpos_report_impact(text)
    assert data.startswith(b"\x1b@")
    assert data.endswith(b"\x1bd\x04")
    # Contains ASCII 'FIELD PRINTER'
    assert b"FIELD PRINTER" in data


def test_escpos_report_thermal_wraps_bitmap_with_init_feed_cut() -> None:
    pts = load_points_csv(SAMPLES / "points.csv")
    bmp = render_report_thermal(pts)
    data = escpos_report_thermal(bmp)
    assert data.startswith(b"\x1b@")
    assert b"\x1dv0\x00" in data
    assert data.endswith(b"\x1dV\x01")
