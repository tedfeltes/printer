"""Command-line interface.

Usage examples in ``../README.md``. Every subcommand accepts an
optional ``--escpos`` flag that, instead of writing the "human"
preview file (`.txt`/`.png`), emits the raw ESC/POS bytestream — so
the same tool that renders a preview can drive the physical printer.
"""

from __future__ import annotations

import argparse
import datetime as _dt
import os
import sys
from pathlib import Path

from . import escpos
from .report import (
    ReportHeader,
    render_report_impact,
    render_report_thermal,
    render_stake_tag,
)
from .stakeout import load_points
from .stripplot import PlotOpts, render_strip_plot


def _add_header_args(p: argparse.ArgumentParser) -> None:
    p.add_argument("--project", default="", help="Project name for the header block")
    p.add_argument("--operator", default="", help="Operator initials")
    p.add_argument("--job-id", type=int, default=1, help="Monotonic job number")
    p.add_argument(
        "--fixed-time",
        default=None,
        help="Force a specific timestamp (ISO-8601), useful for reproducible previews / tests",
    )


def _mk_header(args) -> ReportHeader:
    when = _dt.datetime.utcnow()
    if args.fixed_time:
        when = _dt.datetime.fromisoformat(args.fixed_time.replace("Z", "+00:00"))
        if when.tzinfo is not None:
            when = when.astimezone(_dt.timezone.utc).replace(tzinfo=None)
    return ReportHeader(
        project=args.project,
        operator=args.operator,
        job_id=args.job_id,
        when=when,
    )


def _cmd_report(args) -> int:
    points = load_points(args.input)
    header = _mk_header(args)
    if args.format == "impact":
        text = render_report_impact(points, header=header)
        if args.escpos:
            data = escpos.escpos_report_impact(text)
            Path(args.output).write_bytes(data)
        else:
            Path(args.output).write_text(text, encoding="utf-8")
    else:
        bmp = render_report_thermal(points, header=header, width_dots=args.width_dots)
        if args.escpos:
            Path(args.output).write_bytes(escpos.escpos_report_thermal(bmp))
        else:
            bmp.to_png(args.output)
    print(f"Wrote {args.output}")
    return 0


def _cmd_tag(args) -> int:
    points = load_points(args.input)
    header = _mk_header(args)
    try:
        pt = points.by_id(args.point)
    except KeyError:
        print(f"Point {args.point!r} not found in {args.input}", file=sys.stderr)
        return 2
    bmp = render_stake_tag(pt, header=header, width_dots=args.width_dots)
    if args.escpos:
        Path(args.output).write_bytes(escpos.escpos_report_thermal(bmp))
    else:
        bmp.to_png(args.output)
    print(f"Wrote {args.output}")
    return 0


def _cmd_plot(args) -> int:
    opts = PlotOpts(
        width_dots=args.width_dots,
        scale=args.scale,
        orient=args.orient,
        project=args.project,
        job_id=args.job_id,
        scale_label=args.scale_label,
    )
    bmp = render_strip_plot(args.input, opts=opts)
    if args.escpos:
        Path(args.output).write_bytes(escpos.escpos_report_thermal(bmp))
    else:
        bmp.to_png(args.output)
    print(f"Wrote {args.output}")
    return 0


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(prog="pyfieldprint", description=__doc__)
    ap.add_argument("--width-dots", type=int, default=384, help="Print head width in dots (default: 384)")
    sub = ap.add_subparsers(dest="cmd", required=True)

    # report
    p_rep = sub.add_parser("report", help="Render a stakeout report")
    p_rep.add_argument("--format", choices=["impact", "thermal"], default="thermal")
    p_rep.add_argument("--escpos", action="store_true", help="Write ESC/POS bytes instead of preview")
    p_rep.add_argument("input", help="CSV or LandXML point file")
    p_rep.add_argument("output", help="Output path (.txt for impact, .png for thermal, .bin/.escpos for --escpos)")
    _add_header_args(p_rep)
    p_rep.set_defaults(func=_cmd_report)

    # tag
    p_tag = sub.add_parser("tag", help="Render one stake tag")
    p_tag.add_argument("--point", required=True, help="PntID of the stake")
    p_tag.add_argument("--escpos", action="store_true")
    p_tag.add_argument("input", help="CSV or LandXML point file")
    p_tag.add_argument("output", help="Output path (.png or ESC/POS)")
    _add_header_args(p_tag)
    p_tag.set_defaults(func=_cmd_tag)

    # plot
    p_plot = sub.add_parser("plot", help="Rasterize a DXF alignment/plan to a strip plot")
    p_plot.add_argument("--scale", type=float, default=200.0, help="Drawing units per printed mm (default: 200)")
    p_plot.add_argument("--scale-label", default="", help="Text label for the scale bar")
    p_plot.add_argument("--orient", choices=["north_up", "station_forward"], default="north_up")
    p_plot.add_argument("--project", default="")
    p_plot.add_argument("--job-id", type=int, default=1)
    p_plot.add_argument("--escpos", action="store_true")
    p_plot.add_argument("input", help="DXF file")
    p_plot.add_argument("output", help="Output path")
    p_plot.set_defaults(func=_cmd_plot)

    args = ap.parse_args(argv)
    # allow --width-dots on subcommands regardless of top-level ordering
    if not hasattr(args, "width_dots"):
        args.width_dots = 384
    return args.func(args)


if __name__ == "__main__":
    raise SystemExit(main())
