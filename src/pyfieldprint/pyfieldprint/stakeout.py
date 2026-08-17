"""Data model + input parsers for stakeout points.

Two input formats are supported:

- **CSV** — a plain header-first CSV with case-insensitive column names.
  Required: PntID (or PID, Point), and either (N, E) / (Northing, Easting).
  Optional: Z / Elev / Elevation; Sta / Station; Off / Offset; CutFill /
  Cut / Fill; Desc / Description; Group.

- **LandXML 1.2** — `<CgPoints>` block. Alignments and profiles are
  parsed if present but only the point set is returned here; call
  ``load_alignment_landxml`` separately for the alignment.
"""

from __future__ import annotations

import csv
import dataclasses
import io
import re
from pathlib import Path
from typing import Iterable, Iterator, List, Optional, Sequence


@dataclasses.dataclass(frozen=True)
class Point:
    """One stakeout point.

    All linear values are in the same unit as the input file (usually
    US-survey feet or metres). No unit conversion is performed here.
    """

    id: str
    n: float
    e: float
    z: Optional[float] = None
    sta: Optional[float] = None
    off: Optional[float] = None
    cutfill: Optional[float] = None
    desc: str = ""
    group: str = ""

    def format_station(self) -> str:
        """Return station in classic surveyor form: `SSS+FF.FF`."""
        if self.sta is None:
            return ""
        whole = int(self.sta // 100)
        frac = self.sta - (whole * 100)
        return f"{whole:d}+{frac:05.2f}"

    def format_offset(self) -> str:
        """Return offset as `NN.NN L/R` (or empty string)."""
        if self.off is None:
            return ""
        side = "R" if self.off >= 0 else "L"
        return f"{abs(self.off):.2f}{side}"


class PointList(list):
    """Thin ``list[Point]`` wrapper with a couple of surveyor conveniences."""

    def by_id(self, pid: str) -> Point:
        for p in self:
            if p.id == pid:
                return p
        raise KeyError(pid)

    def with_station_sorted(self) -> "PointList":
        keyed = [p for p in self if p.sta is not None]
        unkeyed = [p for p in self if p.sta is None]
        keyed.sort(key=lambda p: (p.sta or 0.0, p.id))
        return PointList(keyed + unkeyed)

    def bounds(self) -> tuple[float, float, float, float]:
        """Return (min_n, min_e, max_n, max_e). Empty list → all zeros."""
        if not self:
            return (0.0, 0.0, 0.0, 0.0)
        ns = [p.n for p in self]
        es = [p.e for p in self]
        return (min(ns), min(es), max(ns), max(es))


# --- CSV ---------------------------------------------------------------

_COL_ALIASES = {
    "id": {"pntid", "pid", "point", "id", "no", "num"},
    "n": {"n", "northing", "north", "y"},
    "e": {"e", "easting", "east", "x"},
    "z": {"z", "elev", "elevation", "zh"},
    "sta": {"sta", "station"},
    "off": {"off", "offset"},
    "cutfill": {"cutfill", "cut", "fill", "cf"},
    "desc": {"desc", "description", "note", "code"},
    "group": {"group", "layer"},
}


def _normalise_header(h: str) -> str:
    h = h.strip().lower()
    for canon, aliases in _COL_ALIASES.items():
        if h in aliases:
            return canon
    return h


def _to_float(v: str) -> Optional[float]:
    if v is None:
        return None
    v = v.strip()
    if not v:
        return None
    try:
        return float(v)
    except ValueError:
        return None


def load_points_csv(source: Path | str | io.IOBase) -> PointList:
    """Parse a CSV point list. See module docstring for column names."""
    if isinstance(source, (str, Path)):
        text = Path(source).read_text(encoding="utf-8-sig")
    else:
        text = source.read()
        if isinstance(text, bytes):
            text = text.decode("utf-8-sig")

    reader = csv.reader(io.StringIO(text))
    rows = list(reader)
    if not rows:
        return PointList()

    header = [_normalise_header(h) for h in rows[0]]

    def idx(name: str) -> int:
        try:
            return header.index(name)
        except ValueError:
            return -1

    idx_id = idx("id")
    idx_n = idx("n")
    idx_e = idx("e")
    idx_z = idx("z")
    idx_sta = idx("sta")
    idx_off = idx("off")
    idx_cf = idx("cutfill")
    idx_desc = idx("desc")
    idx_grp = idx("group")

    if idx_id < 0 or idx_n < 0 or idx_e < 0:
        raise ValueError(
            f"CSV needs at least PntID, N, E columns; got {rows[0]!r}"
        )

    points: PointList = PointList()
    for row in rows[1:]:
        if not row or all((c or "").strip() == "" for c in row):
            continue

        def cell(i: int) -> str:
            return row[i].strip() if 0 <= i < len(row) else ""

        n_val = _to_float(cell(idx_n))
        e_val = _to_float(cell(idx_e))
        if n_val is None or e_val is None:
            continue

        points.append(
            Point(
                id=cell(idx_id) or f"{len(points) + 1}",
                n=n_val,
                e=e_val,
                z=_to_float(cell(idx_z)),
                sta=_to_float(cell(idx_sta)),
                off=_to_float(cell(idx_off)),
                cutfill=_to_float(cell(idx_cf)),
                desc=cell(idx_desc).strip('"'),
                group=cell(idx_grp),
            )
        )
    return points


# --- LandXML -----------------------------------------------------------


def load_points_landxml(source: Path | str) -> PointList:
    """Parse `<CgPoints>` from a LandXML file.

    Uses ``lxml`` for namespace-agnostic parsing (LandXML files vary in
    which namespace prefix they use).
    """
    from lxml import etree

    tree = etree.parse(str(source))
    root = tree.getroot()

    def local(tag: str) -> str:
        return tag.split("}", 1)[-1]

    points: PointList = PointList()
    for cg in root.iter():
        if local(cg.tag).lower() != "cgpoints":
            continue
        for pt in cg:
            if local(pt.tag).lower() != "cgpoint":
                continue
            pid = (
                pt.get("name")
                or pt.get("pntSurv")
                or pt.get("id")
                or str(len(points) + 1)
            )
            desc = pt.get("desc", "") or pt.get("code", "")
            coords = re.split(r"\s+", (pt.text or "").strip())
            if len(coords) < 2:
                continue
            try:
                # LandXML convention: "Northing Easting [Elevation]"
                n_val = float(coords[0])
                e_val = float(coords[1])
                z_val = float(coords[2]) if len(coords) >= 3 else None
            except ValueError:
                continue
            points.append(Point(id=pid, n=n_val, e=e_val, z=z_val, desc=desc))
    return points


# --- generic loader ----------------------------------------------------


def load_points(source: Path | str) -> PointList:
    """Load points from a `.csv` or `.xml` file based on extension."""
    p = Path(source)
    suffix = p.suffix.lower()
    if suffix in {".csv", ".txt"}:
        return load_points_csv(p)
    if suffix in {".xml", ".landxml"}:
        return load_points_landxml(p)
    raise ValueError(f"Unrecognised point file extension: {p.name}")


def iter_lines_for_report(
    points: Iterable[Point], sort_by_station: bool = True
) -> Iterator[Point]:
    """Yield points in the order the report renderer should print them."""
    plist = PointList(points)
    if sort_by_station:
        plist = plist.with_station_sorted()
    yield from plist
