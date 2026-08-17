"""Test config: make ``import pyfieldprint`` work without installation.

Adds ``src/pyfieldprint`` to ``sys.path`` so the pytest suite can run
in-tree without an editable install.
"""

from __future__ import annotations

import sys
from pathlib import Path


ROOT = Path(__file__).parent.parent
PKG_PARENT = ROOT / "src" / "pyfieldprint"

if str(PKG_PARENT) not in sys.path:
    sys.path.insert(0, str(PKG_PARENT))
