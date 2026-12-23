"""Small tools that all the instruments share."""

import numpy as np

RATE = 44100
REFERENCE = 0.1  # The loudness (RMS) of a note at 0 dB.


def gain(decibels):
    return 10.0 ** (np.asarray(decibels) / 20.0)


def seconds(length: float) -> int:
    return max(1, int(round(length * RATE)))


def modes(freqs, amps, decays, length: float, phases=None) -> np.ndarray:
    """A sum of decaying sines: the sound of a string, a skin or a piece of wood after one stroke.

    `decays` is in 1/s. Each sine is a product of a coarse and a fine table, so a note takes
    milliseconds, not seconds.
    """
    freqs, amps, decays = (np.atleast_1d(np.asarray(x, dtype=float)) for x in (freqs, amps, decays))
    keep = (freqs < 17000) & (np.abs(amps) > 1e-6)
    phases = np.zeros(len(freqs)) if phases is None else np.asarray(phases)
    rate = (-decays[keep] + 2j * np.pi * freqs[keep]) / RATE
    start = amps[keep] * np.exp(1j * phases[keep])
    count, block = seconds(length), 512
    coarse = start[:, None] * np.exp(rate[:, None] * (np.arange(count // block + 1) * block))
    fine = np.exp(rate[:, None] * np.arange(block))
    return (coarse.real.T @ fine.imag + coarse.imag.T @ fine.real).ravel()[:count]


def overtones(circle: np.ndarray, amounts, block: int = 4096) -> np.ndarray:
    """The sum of `amounts[k] * sin(k * phase)`, from one turning number `circle`.

    Each amount is a number or a curve. The work goes in small blocks that fit in the cache of the
    processor, which is several times faster than whole arrays.
    """
    result = np.empty(len(circle))
    for start in range(0, len(circle), block):
        turn = circle[start : start + block]
        total = np.zeros(len(turn), dtype=complex)
        for amount in reversed(amounts):
            total += amount[start : start + block] if np.ndim(amount) else amount
            total *= turn
        result[start : start + block] = total.imag
    return result


def shape_spectrum(signal: np.ndarray, curve) -> np.ndarray:
    """Filters with any loudness curve over frequency, without a shift in time."""
    size = 1 << int(np.ceil(np.log2(signal.shape[-1] + 4096)))
    freqs = np.fft.rfftfreq(size, 1 / RATE)
    return np.fft.irfft(np.fft.rfft(signal, size) * curve(freqs), size)[..., : signal.shape[-1]]


def loop_noise(rng, count: int, curve) -> np.ndarray:
    """Noise with a given spectrum. Its end joins its start, so it can play as a loop."""
    freqs = np.fft.rfftfreq(count, 1 / RATE)
    phases = rng.uniform(0, 2 * np.pi, len(freqs))
    noise = np.fft.irfft(np.sqrt(rng.exponential(1, len(freqs))) * curve(freqs) * np.exp(1j * phases), count)
    return noise / (np.sqrt(np.mean(noise**2)) + 1e-12)


def bell(freqs, center: float, width: float):
    """A band around a center. The width is in octaves."""
    return np.exp(-0.5 * (np.log2(np.maximum(freqs, 1.0) / center) / width) ** 2)


def low_pass(freqs, corner: float, order: float = 2):
    return 1 / np.sqrt(1 + (np.asarray(freqs) / corner) ** (2 * order))


def high_pass(freqs, corner: float, order: float = 2):
    return 1 / np.sqrt(1 + (corner / np.maximum(freqs, 1e-3)) ** (2 * order))


def resonances(freqs, peaks, floor: float = 0.3):
    """The answer of a hollow body: a floor, plus a peak for each (frequency, strength, sharpness)."""
    total = np.full(np.shape(freqs), floor, dtype=float)
    for center, strength, q in peaks:
        ratio = np.maximum(freqs, 1.0) / center
        total = total + strength / np.sqrt(1 + (q * (ratio - 1 / ratio)) ** 2)
    return total


def wander(rng, count: int, speed: float, rate: float = RATE) -> np.ndarray:
    """A slow random curve near -1 to 1, as no hand and no breath is constant."""
    points = int(count / rate * speed) + 4
    values = np.clip(rng.normal(0, 0.5, points), -1, 1)
    place = np.arange(count) / rate * speed + rng.uniform(0, 1)
    index = place.astype(int)
    part = place - index
    part = part * part * (3 - 2 * part)
    return values[index] * (1 - part) + values[index + 1] * part


def fade(signal: np.ndarray, start: float, end: float) -> np.ndarray:
    """Rounds the two ends, so no note starts or stops with a click."""
    signal = signal.copy()
    count = signal.shape[-1]
    first, last = min(seconds(start), count), min(seconds(end), count)
    signal[..., :first] *= 0.5 - 0.5 * np.cos(np.pi * np.arange(first) / first)
    signal[..., count - last :] *= 0.5 + 0.5 * np.cos(np.pi * np.arange(1, last + 1) / last)
    return signal


def loudest(signal: np.ndarray, window: float = 0.1) -> float:
    """The RMS of the loudest moment."""
    power = signal**2 if signal.ndim == 1 else np.mean(signal**2, axis=0)
    size = min(seconds(window), len(power))
    total = np.concatenate([[0.0], np.cumsum(power)])
    return float(np.sqrt(np.max(total[size:] - total[:-size]) / size)) + 1e-12


def level(signal: np.ndarray, decibels: float) -> np.ndarray:
    """Sets the loudest moment of a note to a loudness, so every instrument has the same scale."""
    return signal * (REFERENCE * gain(decibels) / loudest(signal))


def pan(signal: np.ndarray, place: float) -> np.ndarray:
    """Mono or stereo to stereo. -1 is left, 1 is right. The power stays the same."""
    angle = (np.clip(place, -1, 1) + 1) * np.pi / 4
    sides = np.array([[np.cos(angle)], [np.sin(angle)]])
    return signal * sides * (1.0 if signal.ndim == 1 else np.sqrt(2))


def add(target: np.ndarray, signal: np.ndarray, at: int) -> None:
    """Mixes a sound into a longer one. The part that does not fit is cut."""
    skip = max(0, -at)
    at = max(0, at)
    count = min(signal.shape[-1] - skip, target.shape[-1] - at)
    if count > 0:
        target[..., at : at + count] += signal[..., skip : skip + count]
