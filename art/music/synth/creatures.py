"""The sea, the night and the small events: crickets, an owl, gulls, wings and splashes."""

import numpy as np

from .dsp import RATE, bell, fade, high_pass, loop_noise, low_pass, seconds
from .nature import _chirp, _phrase, _tide


def sea(rng, length: float = 28) -> np.ndarray:
    """Small waves on a beach. Each one grows, breaks, and goes back with a long, soft hiss."""
    count = seconds(length)
    deep = loop_noise(rng, count, lambda f: bell(f, 190, 1.1) * high_pass(f, 60))
    foam = loop_noise(rng, count, lambda f: bell(f, 1500, 1.2) * low_pass(f, 6000))
    hiss = loop_noise(rng, count, lambda f: bell(f, 3600, 0.9) * low_pass(f, 8000))
    waves, back = np.zeros(count), np.zeros(count)
    # A whole number of waves in the circle, so the end meets the start.
    total = 5
    for i in range(total):
        at = (i + rng.uniform(-0.12, 0.12)) / total * length
        time = (np.arange(count) / RATE - at) % length
        size = rng.uniform(0.65, 1)
        grow = np.clip(1 - (length - time) / 2.2, 0, 1) ** 2
        waves += size * (grow + np.exp(-time / 1.1) * (time < length / 2))
        back += size * (1 - np.exp(-time / 0.7)) * np.exp(-time / 1.9) * (time < length / 2)
    return 0.5 * deep * (0.35 + 0.8 * waves) + 0.42 * foam * waves**1.3 + 0.30 * hiss * (0.05 + back)


def crickets(rng, length: float = 16) -> np.ndarray:
    """Several crickets, each with its own pitch and its own beat. They are soft and not too high."""
    count = seconds(length)
    total = np.zeros(count)
    for _ in range(6):
        pitch, loud = rng.uniform(3300, 4300), rng.uniform(0.25, 1)
        songs = int(rng.integers(13, 24))
        start = rng.uniform(0, length)
        pulses, gap = int(rng.integers(3, 5)), rng.uniform(0.028, 0.036)
        for song in range(songs):
            at = start + song * length / songs + rng.uniform(-0.02, 0.02)
            for pulse in range(pulses):
                size = seconds(gap * 0.72)
                time = np.arange(size) / RATE
                wave = np.sin(2 * np.pi * pitch * (1 - 0.6 * time) * time) * np.sin(np.pi * np.arange(size) / size) ** 1.5
                place = (seconds(at + pulse * gap) + np.arange(size)) % count
                np.add.at(total, place, wave * loud * (0.6 + 0.4 * pulse / pulses))
    air = loop_noise(rng, count, lambda f: bell(f, 420, 1.2) * high_pass(f, 120))
    return total * 0.6 * (0.7 + 0.3 * _tide(rng, count, (1, 2, 3))) + air * 0.05


def owl(rng) -> np.ndarray:
    """A far owl: one long call, then a short, shaking one."""
    base, notes = rng.uniform(360, 400), []
    notes.append((0.03, _chirp(base * np.array([0.93, 1.02, 1.0, 0.95]), 0.7, rng, 0.06, 0.004), 1))
    at = 1.5
    for i in range(5):
        notes.append((at, _chirp(base * np.array([0.98, 1.03, 0.98]), 0.12, rng, 0.06), 0.45 + 0.07 * i))
        at += 0.13
    notes.append((at, _chirp(base * np.array([1.0, 1.04, 0.92]), 0.65, rng, 0.06, 0.004), 0.9))
    return _phrase(notes, at + 0.8)


def gull(rng) -> np.ndarray:
    """A few cries that fall, as from far over the water."""
    at, notes = 0.03, []
    base = rng.uniform(900, 1080)
    for i in range(int(rng.integers(3, 6))):
        length = rng.uniform(0.24, 0.36) * (1.3 if i == 0 else 1)
        points = base * np.array([0.82, 1.28, 1.16, 0.88]) * rng.uniform(0.96, 1.04)
        notes.append((at, _chirp(points, length, rng, 0.55, 0.02), rng.uniform(0.7, 1) * 0.92**i))
        at += length + rng.uniform(0.05, 0.12)
    return _phrase(notes, at + 0.1)


def wings(rng) -> np.ndarray:
    """A group of small birds that flies up: many soft and fast beats of air."""
    length = 1.7
    count = seconds(length)
    air = loop_noise(rng, count, lambda f: bell(f, 720, 1.1) * low_pass(f, 3800) * high_pass(f, 180))
    time = np.arange(count) / RATE
    total = np.zeros(count)
    for _ in range(7):
        rate, start = rng.uniform(12, 17), rng.uniform(0, 0.4)
        beat = np.maximum(np.sin(2 * np.pi * rate * (time - start)), 0) ** 3
        total += np.roll(air, int(rng.integers(count))) * beat * (time > start) * np.exp(-np.maximum(time - start, 0) / 0.42)
    return fade(total, 0.004, 0.3)


def splash(rng, size: float = 1) -> np.ndarray:
    """An animal that falls into the water: a low push, foam, and then drops. A small size is high and short."""
    length = 0.5 + 0.9 * size
    count = seconds(length)
    time = np.arange(count) / RATE
    push = loop_noise(rng, count, lambda f: bell(f, 300 / size**0.6, 1.0)) * np.exp(-time / (0.09 * size)) * np.minimum(time / 0.006, 1)
    foam = loop_noise(rng, count, lambda f: bell(f, 1700 / size**0.3, 1.2) * low_pass(f, 6500))
    foam = foam * np.exp(-time / (0.24 * size)) * np.minimum(time / 0.03, 1)
    drops = np.zeros(count)
    for _ in range(int(10 + 22 * size)):
        freq = rng.uniform(600, 1900)
        part = seconds(0.05)
        t = np.arange(part) / RATE
        wave = np.sin(2 * np.pi * freq * (t + 2.5 * t**2)) * np.exp(-t * 90) * rng.uniform(0.1, 0.5)
        at = int(rng.uniform(0.08, 0.75) * (count - part))
        drops[at : at + part] += fade(wave, 0.002, 0.004)
    return fade(push + 0.6 * foam + 0.35 * drops * np.exp(-time / (0.5 * size)), 0.001, 0.1)
