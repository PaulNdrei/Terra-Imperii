"""A fight: a weapon in the air, a blow on a body and a blow on a shield. No cry and no blood: war is no show here."""

import numpy as np

from .dsp import fade, low_pass, seconds, shape_spectrum
from .percussion import burst, join
from .work import _struck


def swing(rng) -> np.ndarray:
    """A blade in the air: a soft breath of wind that grows and goes."""
    length = rng.uniform(0.22, 0.28)
    time = np.linspace(0, 1, seconds(length))
    middle = rng.uniform(620, 860)
    wind = shape_spectrum(rng.standard_normal(len(time)), lambda f: np.exp(-(((f - middle) / 420) ** 2)))
    return fade(wind / np.max(np.abs(wind)) * np.sin(np.pi * time) ** 2, 0.02, 0.05)


def blow(rng) -> np.ndarray:
    """A blow on cloth and leather: dull and short."""
    body = _struck(rng, [84, 131, 205], [1, 0.6, 0.25], [38, 48, 62], 0.3)
    cloth = low_pass(burst(rng, 0.12, 0.018, 480, 0.9), 1500)
    return fade(join(body, 0.55 * cloth), 0.0015, 0.05)


def shield_blow(rng) -> np.ndarray:
    """A weapon on a shield of thin boards with leather over them, and its metal boss."""
    boards = _struck(rng, [148, 262, 431, 690, 1080], [1, 0.9, 0.6, 0.35, 0.2], [24, 28, 38, 52, 74], 0.45)
    boss = _struck(rng, [980, 1630, 2480], [1, 0.6, 0.3], [26, 34, 46], 0.3)
    return fade(join(boards, 0.12 * boss, 0.6 * burst(rng, 0.06, 0.005, 1300, 0.9)), 0.001, 0.05)
