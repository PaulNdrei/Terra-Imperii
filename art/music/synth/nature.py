"""Wind, water and birds. The loops have no seam: their noise and their slow waves are circles."""

import numpy as np

from .dsp import RATE, bell, fade, high_pass, loop_noise, low_pass, seconds


def _tide(rng, count: int, turns: tuple[int, ...]) -> np.ndarray:
    """A slow curve from 0 to 1 that ends where it starts: a few waves with whole numbers of turns."""
    angle = 2 * np.pi * np.arange(count) / count
    curve = sum(np.sin(n * angle + rng.uniform(0, 6.3)) * n**-0.5 * rng.uniform(0.6, 1) for n in turns)
    return (curve - curve.min()) / (curve.max() - curve.min())


def wind(rng, length: float = 24) -> np.ndarray:
    """Soft wind in trees. The air is low and the leaves are high, and the leaves answer strong wind."""
    count = seconds(length)
    gust = _tide(rng, count, (1, 2, 3, 5, 8))
    air = loop_noise(rng, count, lambda f: bell(f, 210, 0.9) * high_pass(f, 70))
    body = loop_noise(rng, count, lambda f: bell(f, 520, 0.8))
    leaves = loop_noise(rng, count, lambda f: bell(f, 2900, 0.85) * low_pass(f, 6500))
    # Each leaf is a tiny knock, so the high part is grainy and not a constant hiss.
    flutter = 0.55 + 0.45 * np.abs(loop_noise(rng, count, lambda f: low_pass(f, 14, 3)))
    twigs = _tide(rng, count, (3, 7, 11, 17))
    return air * (0.35 + 0.65 * gust) + body * 0.45 * gust**1.3 + leaves * flutter * (0.05 + 0.30 * gust**1.8 * (0.5 + 0.5 * twigs))


def river(rng, length: float = 18) -> np.ndarray:
    """Water between stones: a low flow, and thousands of small air bubbles that ring as they close."""
    count = seconds(length)
    flow = loop_noise(rng, count, lambda f: bell(f, 330, 1.0) * high_pass(f, 90))
    wash = loop_noise(rng, count, lambda f: bell(f, 1300, 0.9) * low_pass(f, 5000))
    total = 0.45 * flow * (0.75 + 0.25 * _tide(rng, count, (2, 3, 5))) + 0.16 * wash * (0.6 + 0.4 * _tide(rng, count, (3, 7, 13)))
    drops = np.zeros(count)
    for _ in range(int(length * 85)):
        # A large bubble is low and long. A small one is high and short.
        freq = 380 * 2 ** (abs(rng.normal(0, 1.0)))
        decay = 0.09 * freq**0.75 * rng.uniform(0.7, 1.4)
        size = min(seconds(5 / decay), seconds(0.25))
        time = np.arange(size) / RATE
        rise = rng.uniform(0.2, 1.6)
        wave = np.sin(2 * np.pi * freq * (time + rise * time**2)) * np.exp(-decay * time)
        wave = fade(wave, 0.002, 0.004) * rng.uniform(0.1, 1) ** 2 * (500 / freq) ** 0.5
        np.add.at(drops, (int(rng.integers(count)) + np.arange(size)) % count, wave)
    return total + 0.55 * drops


def _chirp(freqs, length: float, rng, second: float = 0.12, rough: float = 0.0) -> np.ndarray:
    """One syllable: the pitch goes through the given points. A bird's voice is almost one pure line."""
    count = seconds(length)
    place = np.linspace(0, len(freqs) - 1, count)
    index = np.minimum(place.astype(int), len(freqs) - 2)
    part = place - index
    part = part * part * (3 - 2 * part)
    points = np.array(freqs, dtype=float)
    pitch = points[index] * (1 - part) + points[index + 1] * part
    if rough:
        pitch = pitch * (1 + rough * np.sin(2 * np.pi * rng.uniform(60, 90) * np.arange(count) / RATE))
    phase = 2 * np.pi * np.cumsum(pitch) / RATE
    shape = np.sin(np.pi * np.linspace(0, 1, count) ** rng.uniform(0.6, 0.9)) ** 1.2
    return (np.sin(phase) + second * np.sin(2 * phase)) * shape


def _phrase(syllables: list[tuple[float, np.ndarray, float]], length: float) -> np.ndarray:
    total = np.zeros(seconds(length))
    for at, sound, loud in syllables:
        start = seconds(at)
        size = min(len(sound), len(total) - start)
        total[start : start + size] += sound[:size] * loud
    return total


def blackbird(rng) -> np.ndarray:
    """Slow, low and round, as from a roof in the evening. It ends with a small, high scribble."""
    at, notes = 0.03, []
    for _ in range(int(rng.integers(4, 7))):
        base = rng.uniform(1650, 2500)
        length = rng.uniform(0.11, 0.26)
        points = base * np.array([1, rng.uniform(0.86, 1.2), rng.uniform(0.9, 1.12)])
        notes.append((at, _chirp(points, length, rng, 0.08), rng.uniform(0.7, 1)))
        at += length + rng.uniform(0.02, 0.10)
    for _ in range(int(rng.integers(3, 6))):
        length = rng.uniform(0.03, 0.05)
        notes.append((at, _chirp(rng.uniform(3200, 4600, 3), length, rng, 0.05), rng.uniform(0.12, 0.25)))
        at += length + 0.015
    return _phrase(notes, at + 0.1)


def sparrow(rng) -> np.ndarray:
    """Short chirps of a city bird."""
    at, notes, base = 0.03, [], rng.uniform(2700, 3300)
    for _ in range(int(rng.integers(3, 6))):
        points = base * rng.uniform(0.96, 1.04) * np.array([0.92, 1.32, 1.05, 0.88])
        notes.append((at, _chirp(points, rng.uniform(0.07, 0.10), rng, 0.2, 0.015), rng.uniform(0.6, 1)))
        at += rng.uniform(0.24, 0.48)
    return _phrase(notes, at)


def dove(rng) -> np.ndarray:
    """A wood dove: coo, coo-coo. Very low and soft."""
    base, notes, at = rng.uniform(440, 490), [], 0.03
    for length, pitch, loud in ((0.28, 0.95, 0.7), (0.62, 1.06, 1.0), (0.42, 0.98, 0.8)):
        points = base * pitch * np.array([0.94, 1.03, 1.0, 0.93])
        notes.append((at, _chirp(points, length * rng.uniform(0.95, 1.08), rng, 0.10, 0.012), loud))
        at += length + rng.uniform(0.07, 0.11)
    return _phrase(notes, at + 0.05)
