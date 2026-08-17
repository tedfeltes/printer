"""Smoke test: the reference firmware C files compile clean.

We do not link them or run them (that would require a Zephyr project);
we only assert that they parse and pass ``-Wall -Wextra -Wpedantic
-Werror`` under a stock ``gcc`` in the CI environment.
"""

from __future__ import annotations

import shutil
import subprocess
from pathlib import Path

import pytest


FW = Path(__file__).parent.parent / "firmware" / "reference-mcu"


@pytest.mark.skipif(shutil.which("gcc") is None, reason="gcc not available")
@pytest.mark.parametrize(
    "src",
    [
        "printhead_ftp628.c",
        "printhead_hr200rc.c",
        "escpos_parser.c",
    ],
)
def test_reference_firmware_c_file_compiles_clean(tmp_path: Path, src: str) -> None:
    out = tmp_path / (src.replace(".c", ".o"))
    result = subprocess.run(
        [
            "gcc",
            "-Wall",
            "-Wextra",
            "-Wpedantic",
            "-Werror",
            "-std=c99",
            "-c",
            str(FW / src),
            "-o",
            str(out),
        ],
        capture_output=True,
        text=True,
    )
    assert result.returncode == 0, result.stderr
    assert out.exists()
