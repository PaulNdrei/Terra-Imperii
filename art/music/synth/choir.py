"""A low, soft choir that holds long notes. Each note has several singers, and no two are equal."""

import numpy as np

from .dsp import RATE, bell, fade, level, low_pass, overtones, pan, resonances, seconds, shape_spectrum, wander

# The first resonances of the mouth and the throat: (hertz, strength, sharpness).
VOWELS = {
    "oo": ((330, 1.0, 5), (720, 0.28, 6), (2500, 0.02, 8)),
    "oh": ((430, 1.0, 5), (800, 0.50, 6), (2600, 0.04, 8)),
    "ah": ((640, 1.0, 5), (1080, 0.55, 6), (2650, 0.06, 8)),
}


def sing(freq: float, loud: float, length: float, rng, singers: int = 6) -> np.ndarray:
    """One note of the choir, in stereo. The mouth opens from "oo" to "oh" or "ah" in the middle."""
    rise, fall = min(0.9, length * 0.4), min(1.4, length * 0.5)
    count = seconds(length + fall)
    time = np.arange(count) / RATE
    openness = np.sin(np.pi * np.clip(time / (length + fall), 0, 1)) ** 1.5
    wide = "ah" if freq > 200 else "oh"
    count_of = min(26, int(5000 / freq))
    total = np.zeros((2, count))
    for singer in range(singers):
        late = rng.uniform(0, 0.16)
        shake = np.clip((time - late - 0.5) / 0.9, 0, 1) * rng.uniform(9, 19)
        turn = 2 * np.pi * rng.uniform(4.7, 5.9) * time + rng.uniform(0, 6.3)
        bend = rng.normal(0, 5) + shake * np.sin(turn + 0.8 * wander(rng, count, 1.0)) + 7 * wander(rng, count, 1.5)
        phase = 2 * np.pi * np.cumsum(freq * 2 ** (bend / 1200)) / RATE + rng.uniform(0, 6.3)
        circle = np.exp(1j * phase)
        size = rng.uniform(0.95, 1.06)  # No two throats have the same length.
        places = freq * np.arange(1, count_of + 1)
        source = np.arange(1, count_of + 1) ** -0.9 * low_pass(places, 2400, 1.2)
        closed = source * resonances(places / size, VOWELS["oo"], 0.10)
        opened = source * resonances(places / size, VOWELS[wide], 0.10)
        voice = overtones(circle, closed) * (1 - openness) + overtones(circle, opened) * openness
        air = shape_spectrum(rng.normal(0, 1, count), lambda f: bell(f, 700, 0.9))
        voice += air * 0.03 * np.sqrt(np.mean(voice**2) / np.mean(air**2))
        start = np.clip((time - late) / rise, 0, 1)
        stop = np.clip((length + fall - time) / fall, 0, 1)
        voice *= np.sin(start * np.pi / 2) ** 2 * np.sin(stop * np.pi / 2) ** 2
        voice *= rng.uniform(0.8, 1.1) * (1 + 0.12 * wander(rng, count, 0.8))
        total += pan(voice, (singer / (singers - 1) - 0.5) * 1.3)
    return level(fade(total, 0.02, 0.05), loud)
