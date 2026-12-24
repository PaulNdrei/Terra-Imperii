"""Work: axe, pick, hammer, steps and a tree that falls. Each call gives a new variation."""

import numpy as np

from .dsp import RATE, add, bell, fade, low_pass, modes, seconds, shape_spectrum, wander
from .percussion import burst, join


def _struck(rng, freqs, amps, decays, length: float = 0.6) -> np.ndarray:
    """A solid thing after a blow. Each blow meets another place, so the modes change a little."""
    freqs = np.array(freqs) * rng.uniform(0.95, 1.05) * rng.uniform(0.985, 1.015, len(freqs))
    ring = modes(freqs, np.array(amps) * rng.uniform(0.6, 1.3, len(amps)), decays, length)
    return ring / np.max(np.abs(ring))


def _later(sound: np.ndarray, wait: float) -> np.ndarray:
    return np.concatenate([np.zeros(seconds(wait)), sound])


def _crumbs(rng, count: int, length: float, low: float, high: float) -> np.ndarray:
    """Small pieces that fall after the blow."""
    total = np.zeros(seconds(length + 0.08))
    for _ in range(count):
        at = length * rng.uniform(0, 1) ** 1.6
        grain = burst(rng, 0.03, rng.uniform(0.002, 0.006), rng.uniform(low, high), 0.5)
        add(total, fade(grain, 0.001, 0.005) * rng.uniform(0.15, 1) * (1 - 0.7 * at / length), seconds(at))
    return total


def axe(rng) -> np.ndarray:
    """An axe in a living trunk: a dull, deep body, a short bite, and chips."""
    trunk = _struck(rng, [128, 214, 347, 512, 790, 1180], [0.7, 0.9, 0.9, 0.7, 0.5, 0.3], [30, 32, 38, 50, 70, 95])
    bite = burst(rng, 0.06, 0.006, 1500, 1.0)
    split = burst(rng, 0.10, 0.018, 620, 0.8)
    blade = _struck(rng, [2350, 3720], [1, 0.5], [55, 70], 0.2)
    chips = _later(_crumbs(rng, 7, 0.35, 900, 2600), 0.09)
    return fade(join(0.75 * trunk, 0.85 * bite, 0.75 * split, 0.08 * blade, 0.12 * chips), 0.0012, 0.05)


def stone_on_trunk(rng) -> np.ndarray:
    """A stone in the hand hits a living trunk: a dull knock and a dry click. It has no blade, so no wood splits."""
    trunk = _struck(rng, [104, 176, 291, 438, 640], [0.9, 1.0, 0.7, 0.4, 0.2], [38, 42, 52, 70, 95])
    stone = _struck(rng, [980, 1610, 2480], [1, 0.6, 0.25], [85, 110, 140], 0.4)
    knock = burst(rng, 0.05, 0.005, 780, 0.9)
    bark = _later(_crumbs(rng, 4, 0.22, 700, 1900), 0.06)
    return fade(join(0.8 * trunk, 0.22 * stone, 0.55 * knock, 0.07 * bark), 0.0014, 0.05)


def pick(rng) -> np.ndarray:
    """An iron pick on stone: a hard crack, a short ring of the iron, and gravel."""
    rock = _struck(rng, [190, 420, 910, 1480], [1, 0.8, 0.5, 0.3], [60, 70, 90, 110], 0.3)
    iron = _struck(rng, [1310, 2140, 3390, 4720], [1, 0.75, 0.4, 0.15], [13, 17, 24, 34], 0.6)
    crack = burst(rng, 0.08, 0.005, 2100, 1.1)
    gravel = _later(_crumbs(rng, 14, 0.45, 900, 3000), 0.05)
    return fade(join(rock, 0.24 * iron, 0.7 * crack, 0.13 * gravel), 0.001, 0.06)


def hammer(rng) -> np.ndarray:
    """A hammer on a wooden peg in a beam."""
    beam = _struck(rng, [236, 398, 655, 1020, 1530], [0.8, 0.9, 0.8, 0.55, 0.3], [30, 36, 48, 62, 85], 0.4)
    head = _struck(rng, [1720, 2890], [1, 0.4], [40, 60], 0.25)
    return fade(join(beam, 0.13 * head, 0.6 * burst(rng, 0.05, 0.004, 1500, 0.9)), 0.001, 0.05)


def footstep(rng) -> np.ndarray:
    """A sandal on a dirt road: the heel, then the sole, with a little sand."""
    heel = _struck(rng, [72, 118, 190], [1, 0.6, 0.3], [55, 65, 80], 0.2)
    heel = join(heel, 0.5 * burst(rng, 0.09, 0.014, 420, 0.9))
    sole = burst(rng, 0.13, 0.026, 700, 0.9)
    sole = fade(sole, 0.012, 0.03)
    sand = _crumbs(rng, 12, 0.12, 1200, 3200)
    wait = rng.uniform(0.055, 0.085)
    return fade(join(heel, _later(0.32 * sole, wait), _later(0.10 * sand, wait * 0.6)), 0.002, 0.03)


def falling_tree(rng) -> np.ndarray:
    """The trunk creaks faster and faster, breaks, the leaves rush, and the ground answers.

    The picture has the same moments: `src/Play/Falls/TreeFall.cs`.
    """
    total = np.zeros(seconds(6.5))
    fall = 2.3 + rng.uniform(-0.2, 0.2)
    at = 0.05
    while at < fall:
        # Wood that bends slips in small steps. The steps come closer near the break.
        share = at / fall
        fiber = _struck(rng, [310, 540, 870, 1390], [1, 0.8, 0.5, 0.2], [70, 80, 95, 120], 0.12)
        add(total, fiber * (0.05 + 0.20 * share**2) * rng.uniform(0.4, 1), seconds(at))
        at += (0.085 - 0.055 * share) * rng.uniform(0.5, 1.6)
    for _ in range(5):
        crack = join(_struck(rng, [240, 430, 760], [1, 0.8, 0.5], [35, 45, 60], 0.3), burst(rng, 0.09, 0.012, 1100, 1.0))
        add(total, crack * rng.uniform(0.35, 0.6), seconds(fall + rng.uniform(-0.25, 0.15)))
    count = seconds(2.6)
    time = np.arange(count) / RATE
    land = 1.35
    rush = shape_spectrum(rng.normal(0, 1, count), lambda f: bell(f, 1500, 1.0) * low_pass(f, 5000))
    rush *= np.where(time < land, (time / land) ** 2.2, np.exp(-(time - land) / 0.38)) * (1 + 0.5 * wander(rng, count, 18))
    add(total, fade(rush / np.max(np.abs(rush)), 0.05, 0.2) * 0.45, seconds(fall))
    ground = _struck(rng, [47, 71, 108, 163], [1, 0.9, 0.6, 0.35], [7, 9, 13, 20], 1.2)
    ground = join(ground, 0.4 * burst(rng, 0.4, 0.07, 240, 1.0))
    add(total, fade(ground, 0.006, 0.2), seconds(fall + land))
    add(total, 0.5 * fade(ground, 0.006, 0.2)[: seconds(0.7)], seconds(fall + land + 0.27))
    for _ in range(16):
        twig = burst(rng, 0.04, 0.005, rng.uniform(700, 2200), 0.6)
        add(total, twig * rng.uniform(0.04, 0.22), seconds(fall + land + abs(rng.normal(0.1, 0.45))))
    return fade(total, 0.02, 0.6)
