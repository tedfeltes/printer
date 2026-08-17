import datetime as dt
from pathlib import Path

from pyfieldprint import load_points_csv
from pyfieldprint.report import (
    IMPACT_WIDTH,
    ReportHeader,
    render_report_impact,
    render_report_thermal,
    render_stake_tag,
)


SAMPLES = Path(__file__).parent.parent / "samples"


def _fixed_header() -> ReportHeader:
    return ReportHeader(
        project="RTE7-STA10-STA25",
        operator="TF",
        job_id=147,
        when=dt.datetime(2026, 8, 17, 14, 22),
    )


def test_impact_report_stays_within_24_columns() -> None:
    pts = load_points_csv(SAMPLES / "points.csv")
    text = render_report_impact(pts, header=_fixed_header())
    for line in text.splitlines():
        assert len(line) <= IMPACT_WIDTH, (len(line), repr(line))


def test_impact_report_contains_key_fields() -> None:
    pts = load_points_csv(SAMPLES / "points.csv")
    text = render_report_impact(pts, header=_fixed_header())
    assert "FIELD PRINTER" in text
    assert "J#00147" in text
    assert "10 STAKES" in text
    # Sanitisation: no lowercase letters, no unknown symbols.
    assert not any(c.islower() for c in text)


def test_impact_report_is_deterministic() -> None:
    pts = load_points_csv(SAMPLES / "points.csv")
    h = _fixed_header()
    a = render_report_impact(pts, header=h)
    b = render_report_impact(pts, header=h)
    assert a == b


def test_thermal_report_dimensions_and_pixels() -> None:
    pts = load_points_csv(SAMPLES / "points.csv")
    bmp = render_report_thermal(pts, header=_fixed_header())
    assert bmp.width == 384
    # Some black pixels must exist (header, rules, digits).
    pixels = bmp.img.getdata()
    n_black = sum(1 for p in pixels if p == 0)
    assert n_black > 500, n_black


def test_stake_tag_renders_and_has_id() -> None:
    pts = load_points_csv(SAMPLES / "points.csv")
    bmp = render_stake_tag(pts.by_id("102"), header=_fixed_header())
    assert bmp.width == 384
    assert bmp.height >= 200
    n_black = sum(1 for p in bmp.img.getdata() if p == 0)
    assert n_black > 300
