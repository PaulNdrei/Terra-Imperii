"""Hands of people who keep the beat of a song. No two pairs of hands are equal, and no two clap together."""

import numpy as np

from .dsp import RATE, add, bell, fade, level, low_pass, shape_spectrum


def _palms(rng, center: float, decay: float) -> np.ndarray:
    """One pair of hands. The hollow between the palms gives the clap its pitch."""
    count = int(0.16 * RATE)
    hollow = center * rng.uniform(0.85, 1.18)
    noise = shape_spectrum(rng.normal(0, 1, count),
                           lambda f: (bell(f, hollow, 0.42) + 0.30 * bell(f, hollow * 0.45, 0.5)) * low_pass(f, 1900, 2))
    # Soft skin meets in some milliseconds. A faster start sounds like a fault in the file.
    return fade(noise * np.exp(-np.arange(count) / (decay * RATE)), 0.006, 0.02)


def clap(hit: str, loud: float, rng) -> np.ndarray:
    """`clap` is a small group with hollow hands. `pat` is one person who claps softly."""
    group = hit == "clap"
    total = np.zeros(int(0.30 * RATE))
    for index in range(5 if group else 1):
        late = int(abs(rng.normal(0, 0.011)) * RATE) if index else 0
        add(total, _palms(rng, 1050 if group else 820, 0.017 if group else 0.013) * rng.uniform(0.6, 1), late)
    return level(fade(total, 0.0015, 0.05), loud)
