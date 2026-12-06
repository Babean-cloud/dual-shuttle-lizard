"""Import the design model quietly: every number used by the simulation comes from here.

`C` is design/check_b2.py imported as a module, so the simulation sees the parameter table
(design/B2_骨架.md + facts.md) and the derived values check_b2 computes (sh_up_dz, cart_y1, layer reach,
load cases, ...). Importing it re-runs the checks and rewrites the same CHECK block (no change).
"""
import os
import pathlib
import sys

ROOT = pathlib.Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "design"))

_so, sys.stdout = sys.stdout, open(os.devnull, "w", encoding="utf-8")
try:
    import check_b2 as C  # noqa: E402
finally:
    sys.stdout.close()
    sys.stdout = _so

OUT = ROOT / "sim" / "results"
OUT.mkdir(parents=True, exist_ok=True)
