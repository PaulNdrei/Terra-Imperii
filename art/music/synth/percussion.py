"""Skin, bronze, wood and stone. Each stroke is a set of ringing modes and a short noise."""

import numpy as np

from .dsp import RATE, bell, fade, level, low_pass, modes, shape_spectrum

# A round skin moves in these ratios (the zeros of the Bessel functions). Air makes the lowest deeper.
SKIN = np.array([1.0, 1.66, 2.23, 2.42, 2.79, 3.06, 3.31, 3.65, 3.81, 4.22])


def burst(rng, length: float, decay: float, center: float, width: float) -> np.ndarray:
    """A short noise, such as the touch of a finger or a crack."""
    noise = shape_spectrum(rng.normal(0, 1, int(length * RATE)), lambda f: bell(f, center, width))
    noise = noise * np.exp(-np.arange(len(noise)) / (decay * RATE))
    return noise / (np.max(np.abs(noise)) + 1e-9)


def join(*sounds: np.ndarray) -> np.ndarray:
    total = np.zeros(max(len(sound) for sound in sounds))
    for sound in sounds:
        total[: len(sound)] += sound
    return total


def drum(hit: str, loud: float, rng) -> np.ndarray:
    """A frame drum. `dum` is the thumb near the center, `tek` and `ka` are fingers at the edge."""
    force = np.clip((loud + 20) / 24, 0, 1)
    base = 82 * rng.uniform(0.985, 1.015)
    if hit == "roll":
        total = np.zeros(int(1.3 * RATE))
        for index in range(11):
            one = drum("ka" if index % 2 else "tek", loud - 9 + index * 0.8, rng)
            at = int((index * 0.082 + rng.normal(0, 0.004)) * RATE) if index else 0
            total[at : at + len(one)] += one[: len(total) - at]
        return level(fade(total, 0.001, 0.1), loud - 4)
    if hit == "dum":
        amps = np.array([1.0, 0.42, 0.20, 0.16, 0.10, 0.08, 0.05, 0.04, 0.03, 0.02])
        decays = 5.5 + 5.5 * (SKIN - 1) * 1.7
        touch, center = 0.05 + 0.10 * force, 420
    else:
        amps = np.array([0.22, 0.55, 0.75, 0.6, 0.55, 0.5, 0.42, 0.35, 0.3, 0.2])
        decays = 15 + 9 * SKIN * (1.0 if hit == "tek" else 1.7)
        touch, center = 0.20 + 0.15 * force, 1500 if hit == "tek" else 1100
    freqs = base * SKIN * rng.uniform(0.99, 1.01, len(SKIN))
    ring = modes(freqs, amps * rng.uniform(0.8, 1.2, len(SKIN)), decays, 1.0)
    # A hard stroke stretches the skin for a moment, so the pitch falls a little.
    drop = modes(freqs[:2] * 1.10, amps[:2] * 0.5 * force, [38, 45], 0.2)
    sound = join(ring, drop, burst(rng, 0.05, 0.007, center, 0.8) * touch * np.max(np.abs(ring)))
    return level(fade(sound, 0.0015, 0.15), loud if hit == "dum" else loud - 3)


def cymbala(hit: str, loud: float, rng) -> np.ndarray:
    """Two small bronze bowls. `touch` lets their edges meet softly, `clash` is fuller."""
    full = hit == "clash"
    base = 640 * rng.uniform(0.99, 1.01)
    ratios = np.array([1, 1.52, 2.09, 2.61, 2.94, 3.55, 4.02, 4.71, 5.35, 6.12, 6.9, 7.7])
    freqs = np.concatenate([base * ratios, base * 1.013 * ratios])
    amps = np.tile(ratios**-0.7 * low_pass(base * ratios, 2600 if full else 2000, 1.5), 2)
    amps = amps * rng.uniform(0.6, 1.2, len(amps))
    decays = 1.3 + freqs / 1700
    ring = modes(freqs, amps, decays * (1 if full else 1.4), 3.2, rng.uniform(0, 6.28, len(freqs)))
    return level(fade(ring, 0.006 if full else 0.004, 0.4), loud)


def sistrum(loud: float, rng) -> np.ndarray:
    """Loose bronze rings on rods, shaken once."""
    total = np.zeros(int(0.45 * RATE))
    for _ in range(9):
        at = int(abs(rng.normal(0.03, 0.03)) * RATE)
        freqs = rng.uniform(2300, 6200, 4)
        ring = modes(freqs, rng.uniform(0.3, 1, 4) * low_pass(freqs, 3200), rng.uniform(22, 50, 4), 0.25)
        size = min(len(ring), len(total) - at)
        total[at : at + size] += fade(ring, 0.002, 0.03)[:size] * rng.uniform(0.3, 1)
    return level(total, loud)


def knock(hit: str, loud: float, rng) -> np.ndarray:
    """A builder sets a piece in its place: `wood` for a beam, `stone` for a block, `tap` for a peg."""
    sizes = {
        "wood": ([148, 262, 431, 655, 940], [1, 0.8, 0.5, 0.3, 0.15], [24, 30, 38, 52, 70], 700),
        "stone": ([92, 171, 505, 1130, 1720], [1, 0.7, 0.32, 0.2, 0.12], [36, 42, 60, 75, 95], 900),
        "tap": ([412, 733, 1190, 1890], [1, 0.6, 0.35, 0.15], [42, 55, 70, 90], 1300),
    }
    freqs, amps, decays, center = sizes[hit]
    ring = modes(np.array(freqs) * rng.uniform(0.96, 1.04), np.array(amps) * rng.uniform(0.8, 1.2, len(amps)),
                 decays, 0.5)
    grit = burst(rng, 0.12, 0.016 if hit == "stone" else 0.006, center, 1.0)
    return level(fade(join(ring, grit * np.max(np.abs(ring)) * 0.4), 0.0012, 0.05), loud)
