"""Everything that a person blows: aulos, wood flute, cornu, tuba, and the long flute and double clarinet of Egypt.

One breath is one long tone. The pitch glides from note to note, the tongue makes a small dip, the
vibrato starts late, and the tone gets brighter when it gets louder. This is what makes a tone sound
blown and not switched on.
"""

from dataclasses import dataclass, replace

import numpy as np

from .dsp import RATE, bell, fade, high_pass, level, low_pass, overtones, resonances, seconds, shape_spectrum, wander

STEP = 64  # The slow curves have one point for each 64 samples.
SLOW = RATE / STEP


@dataclass(frozen=True)
class Tone:
    """One note inside a breath. The times are in seconds from the start of the breath."""

    at: float
    length: float
    freq: float
    loud: float
    slide: bool = False
    slur: bool = False  # No tongue: an ornament, or a note tied to the one before.


@dataclass(frozen=True)
class Voice:
    overtones: tuple[float, ...]
    body: tuple[tuple[float, float, float], ...]
    corner: float  # Above this frequency the tone gets dark.
    dark: float  # The strength of each next overtone in a soft tone.
    bright: float  # The same in a loud tone.
    attack: float
    release: float
    glide: float
    vibrato: float  # In cents.
    speed: float  # Of the vibrato, in hertz.
    tremble: float  # Vibrato of the loudness, 0 to 1.
    breath: float  # Noise of the air, compared with the tone.
    air: tuple[float, float]  # The center of that noise, and its width in octaves.
    scoop: float  # Cents below the note at the start.
    apart: float = 0.0  # Cents between two pipes that play the same tune. Zero means one pipe.


# Two narrow pipes with a double reed, soft as a duduk: odd overtones win.
AULOS = Voice((1, 0.30, 0.62, 0.22, 0.40, 0.16, 0.24, 0.10, 0.13, 0.06, 0.07, 0.04, 0.04, 0.02),
              ((480, 1.0, 1.6), (1050, 0.45, 2.2)), 2300, 0.66, 0.98,
              0.085, 0.13, 0.050, 17, 5.1, 0.10, 0.035, (1500, 0.9), 38)
FLUTE = Voice((1, 0.24, 0.13, 0.035, 0.022, 0.01), ((700, 0.5, 0.8),), 2600, 0.6, 1.0,
              0.070, 0.12, 0.030, 9, 4.7, 0.16, 0.075, (1300, 1.0), 22)
CORNU = Voice(tuple(1.0 / (k**0.35) for k in range(1, 26)), ((330, 0.9, 1.0), (750, 0.5, 1.5)), 2300, 0.42, 0.90,
              0.095, 0.20, 0.045, 7, 4.6, 0.05, 0.018, (700, 1.0), 45)
TUBA = Voice(tuple(1.0 / (k**0.25) for k in range(1, 24)), ((620, 0.8, 1.1), (1200, 0.5, 1.6)), 2300, 0.45, 0.85,
             0.050, 0.15, 0.030, 8, 5.0, 0.05, 0.018, (1100, 1.0), 45)
# A wide cane with an open end: more air than the wood flute, and a darker tone.
LONG_FLUTE = Voice((1, 0.34, 0.20, 0.05, 0.03, 0.01), ((480, 0.6, 0.8),), 1900, 0.6, 1.0,
                   0.095, 0.16, 0.045, 11, 4.3, 0.18, 0.13, (1000, 1.1), 34)
# Two canes side by side, each with a single reed. A pipe with a closed end has odd overtones. The holes
# of the two are never cut exactly alike, so the tones beat against each other.
CLARINET = Voice((1, 0.06, 0.55, 0.07, 0.30, 0.06, 0.16, 0.04, 0.08, 0.02, 0.04), ((420, 0.9, 1.2), (980, 0.3, 2.0)),
                 1900, 0.60, 0.92, 0.050, 0.10, 0.030, 5, 4.8, 0.04, 0.030, (1200, 0.9), 20, 11)


def _smooth(curve: np.ndarray, length: float) -> np.ndarray:
    size = max(3, int(length * SLOW)) | 1
    window = np.hanning(size + 2)[1:-1]
    return np.convolve(np.pad(curve, size // 2, mode="edge"), window / window.sum(), mode="valid")


def blow(voice: Voice, tones: list[Tone], rng) -> np.ndarray:
    """One breath with one or more notes."""
    if voice.apart:
        one = replace(voice, apart=0.0)
        low, high = (blow(one, [replace(t, freq=t.freq * 2 ** (side * voice.apart / 2400)) for t in tones], rng)
                     for side in (-1, 1))
        return level(low + 0.8 * high, max(tone.loud for tone in tones))
    end = tones[-1].at + tones[-1].length
    points = int((end + voice.release) * SLOW) + 2
    time = np.arange(points) / SLOW
    starts = [min(int(tone.at * SLOW), points - 1) for tone in tones] + [points]
    pitch, loud, shake, tongue = np.zeros(points), np.zeros(points), np.zeros(points), np.ones(points)
    for tone, first, last in zip(tones, starts, starts[1:]):
        inside = time[first:last] - tone.at
        pitch[first:last] = np.log2(tone.freq)
        # A held note swells and falls again, as breath does.
        swell = 1.8 * np.sin(np.pi * np.clip(inside / tone.length, 0, 1) ** 0.8) if tone.length > 0.9 else 0
        loud[first:last] = tone.loud + swell
        shake[first:last] = np.clip((inside - 0.28) / 0.7, 0, 1) * (tone.length > 0.45)
        if first > 0 and not tone.slur:
            tongue *= 1 - 0.55 * np.exp(-0.5 * ((time - tone.at) / 0.016) ** 2)
    pitch = _smooth(pitch, voice.glide)
    for index, tone in enumerate(tones):
        if index == 0 or tone.slide:
            depth, slow = (170, 0.075) if tone.slide else (voice.scoop, 0.035)
            after = time >= tone.at
            pitch -= after * _smooth(after * 1.0, 0.02) * depth / 1200 * np.exp(-np.maximum(time - tone.at, 0) / slow)
    turn = 2 * np.pi * np.cumsum(voice.speed * (1 + 0.12 * wander(rng, points, 1.5, SLOW))) / SLOW
    shake = _smooth(shake, 0.12) * (1 + 0.35 * wander(rng, points, 1.0, SLOW))
    pitch += (voice.vibrato * shake * np.sin(turn) + 5 * wander(rng, points, 2.5, SLOW)) / 1200
    loud = _smooth(loud, 0.09)
    rise = np.clip(time / voice.attack, 0, 1)
    fall = np.clip((end + voice.release - time) / voice.release, 0, 1)
    shape = np.sin(rise * np.pi / 2) ** 2 * np.sin(fall * np.pi / 2) ** 2 * tongue
    strength = shape * (1 + voice.tremble * shake * np.sin(turn + 0.5) + 0.05 * wander(rng, points, 6, SLOW))
    force = np.clip((loud + 20) / 24, 0, 1) * (0.35 + 0.65 * shape) * (1 + voice.tremble * shake * np.sin(turn + 0.5))
    tilt = np.clip(voice.dark + (voice.bright - voice.dark) * force, 0.05, 1.0)

    count = points * STEP
    fine, coarse = np.arange(count), np.arange(points) * STEP

    def full(curve: np.ndarray) -> np.ndarray:
        return np.interp(fine, coarse, curve)

    freq = 2.0 ** full(pitch)
    phase = 2 * np.pi * np.cumsum(freq) / RATE
    circle = full(tilt) * np.exp(1j * phase)
    freqs = 2.0**pitch
    amounts = []
    for number, share in enumerate(voice.overtones, 1):
        place = freqs * number
        amount = share * resonances(place, voice.body, 0.5) * low_pass(place, voice.corner, 1.6)
        amounts.append(full(_smooth(amount * (place < 15000), 0.03)))
    tone = overtones(circle, amounts)
    center, width = voice.air
    air = shape_spectrum(rng.normal(0, 1, count), lambda f: bell(f, center, width) * high_pass(f, 250))
    air *= np.sqrt(np.mean(tone**2)) / np.sqrt(np.mean(air**2))
    # The start of a note has more air than its middle.
    puff = 1 + 2.5 * np.exp(-time / 0.05)
    result = (tone + air * voice.breath * (1 + 0.6 * np.sin(phase)) * full(puff)) * full(strength * 10 ** (loud / 20))
    return level(fade(result, 0.004, 0.02), max(tone.loud for tone in tones))[: seconds(end + voice.release)]
