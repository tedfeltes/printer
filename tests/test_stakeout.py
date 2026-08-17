from pathlib import Path

import io

from pyfieldprint import load_points, load_points_csv, load_points_landxml
from pyfieldprint.stakeout import Point


SAMPLES = Path(__file__).parent.parent / "samples"


def test_csv_roundtrip_columns() -> None:
    pts = load_points_csv(SAMPLES / "points.csv")
    assert len(pts) == 10
    assert pts[0].id == "101"
    assert pts[0].desc == "CP1"
    assert pts[0].sta == 1250.00
    assert pts[0].off == 0.00
    assert pts[0].cutfill == 0.12
    # Every point has n, e, z at least
    for p in pts:
        assert p.n > 0 and p.e > 0
        assert p.z is not None


def test_csv_column_aliases_are_normalised() -> None:
    csv = "\n".join(
        [
            "point,northing,easting,elev,station,offset,description",
            "A1,100.0,200.0,50.5,10.0,-1.5,CORNER",
            "A2,,,,,,",  # blank row should be skipped
            "A3,110.0,210.0,50.9,20.0,2.5,MID",
        ]
    )
    pts = load_points_csv(io.StringIO(csv))
    ids = [p.id for p in pts]
    assert ids == ["A1", "A3"], ids
    assert pts[0].desc == "CORNER"
    assert pts[0].sta == 10.0


def test_station_formatting() -> None:
    p = Point(id="1", n=0, e=0, sta=1263.5)
    assert p.format_station() == "12+63.50"


def test_offset_formatting_signed() -> None:
    r = Point(id="R", n=0, e=0, off=4.25).format_offset()
    l = Point(id="L", n=0, e=0, off=-4.25).format_offset()
    assert r == "4.25R"
    assert l == "4.25L"


def test_landxml_loader() -> None:
    pts = load_points_landxml(SAMPLES / "points.xml")
    assert len(pts) == 5
    assert pts[0].id == "101"
    assert pts[0].n == 4783102.412
    assert pts[0].desc == "CP1"


def test_generic_loader_picks_by_extension() -> None:
    a = load_points(SAMPLES / "points.csv")
    b = load_points(SAMPLES / "points.xml")
    assert len(a) == 10
    assert len(b) == 5
