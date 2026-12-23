"""Finds the synthesizer, which lives outside the test folder."""

import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[3] / "art" / "music"))


def cents(found: float, wanted: float) -> float:
    return 1200 * math.log2(found / wanted)
