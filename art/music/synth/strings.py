"""Plucked gut strings: the lyre, the larger kithara, the arched harp of Egypt and the lyre of the Levant.

The model is the real physics of a string: each overtone has its own strength (from the place and the
softness of the pluck), its own small detune (stiffness) and its own decay (gut eats high overtones
fast). The hollow body then makes some of them louder, and it knocks a little at each pluck.
"""

from dataclasses import dataclass

import numpy as np

from .dsp import RATE, bell, fade, level, modes, resonances, shape_spectrum


@dataclass(frozen=True)
class Strings:
    body: tuple[tuple[float, float, float], ...]
    place: float  # Where the finger plucks, as a share of the string.
    stiffness: float
    drain: float  # How fast the body takes energy from the string, in 1/s.
    quality: float  # How well the gut itself keeps energy.
    soft: float  # The corner of the brightness for a soft pluck, in hertz.
    hard: float  # The same for a strong pluck.
    knock: float


# A tortoise shell with a skin on top: small, clear, short.
LYRE = Strings(((215, 1.0, 5), (410, 0.8, 6), (690, 0.5, 6), (1150, 0.35, 5)),
               0.21, 6e-5, 1.25, 900, 1100, 5600, 0.10)
# A wooden box as large as a chest: deep, warm, long.
KITHARA = Strings(((105, 1.2, 4), (196, 1.0, 5), (330, 0.6, 5), (560, 0.4, 5)),
                  0.27, 4e-5, 0.85, 950, 750, 4000, 0.13)
# A wooden ladle with a skin on top. The fingers pluck near the middle, with no plectrum: round and dark.
HARP = Strings(((135, 1.1, 3), (270, 0.8, 4), (455, 0.4, 4)),
               0.40, 3e-5, 1.0, 800, 620, 2500, 0.07)
# The lyre of the Levant: a flat wooden box and a plectrum near the end of the string. Bright and quick.
KINNOR = Strings(((260, 0.9, 5), (520, 0.9, 5), (930, 0.6, 5), (1500, 0.3, 5)),
                 0.16, 8e-5, 1.9, 800, 1400, 3000, 0.09)


def pluck(voice: Strings, freq: float, loud: float, length: float, rng) -> np.ndarray:
    """One string. It rings for its natural time, at most `length` seconds."""
    force = np.clip((loud + 20) / 24, 0, 1)
    count = min(48, int(12000 / freq))
    k = np.arange(1, count + 1)
    place = voice.place * rng.uniform(0.88, 1.12)
    freqs = freq * k * np.sqrt(1 + voice.stiffness * k**2) / np.sqrt(1 + voice.stiffness)
    corner = voice.soft + (voice.hard - voice.soft) * force
    # The corner follows the pitch a little: a short string is stiffer under the same finger.
    corner = max(corner, freq * 1.6)
    amps = np.sin(np.pi * k * place) / k * np.exp(-((freqs / corner) ** 1.1))
    # A small body moves little air at low frequencies, so the overtones reach the ear better.
    amps = amps * resonances(freqs, voice.body, 1.0) * np.minimum(freqs / 300, 5) ** 0.55 * rng.uniform(0.85, 1.15, count)
    decays = voice.drain * (freq / 220) ** 0.35 + np.pi * freqs / voice.quality
    # The string swings in two directions. One gives its energy to the body faster, and the two are
    # not exactly in tune. This gives the quick start, the long tail and a slow, live beat.
    spread = 1 + rng.uniform(0.00015, 0.00045)
    parts = modes(np.concatenate([freqs, freqs * spread]), np.concatenate([amps, 0.42 * amps]),
                  np.concatenate([decays * 1.45, decays * 0.62]), length)
    skin = [(c * rng.uniform(0.98, 1.02), s) for c, s, _ in voice.body]
    thump = modes([c for c, _ in skin], [s for _, s in skin], [30 + c / 9 for c, _ in skin], min(0.25, length))
    noise = shape_spectrum(rng.normal(0, 1, int(0.02 * RATE)), lambda f: bell(f, corner * 1.2, 0.8))
    noise *= np.exp(-np.arange(len(noise)) / (0.004 * RATE))
    peak = np.max(np.abs(parts)) + 1e-9
    parts[: len(thump)] += thump * voice.knock * peak * (0.5 + force) / np.max(np.abs(thump))
    size = min(len(noise), len(parts))
    parts[:size] += noise[:size] * voice.knock * 0.5 * peak * force / (np.max(np.abs(noise)) + 1e-9)
    return level(fade(parts, 0.0025, 0.30), loud)
