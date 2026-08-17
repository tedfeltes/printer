from pathlib import Path

from pyfieldprint.stripplot import PlotOpts, render_strip_plot


SAMPLES = Path(__file__).parent.parent / "samples"


def test_strip_plot_renders_alignment() -> None:
    bmp = render_strip_plot(
        SAMPLES / "alignment.dxf",
        opts=PlotOpts(scale=2.0, project="RTE7", job_id=147, scale_label='1mm=2u'),
    )
    assert bmp.width == 384
    # Nontrivial height (the alignment spans a lot of station).
    assert bmp.height > 100
    n_black = sum(1 for p in bmp.img.getdata() if p == 0)
    assert n_black > 200


def test_strip_plot_station_forward() -> None:
    bmp = render_strip_plot(
        SAMPLES / "alignment.dxf",
        opts=PlotOpts(scale=2.0, orient="station_forward"),
    )
    assert bmp.width == 384
    assert bmp.height > 100
