"""The last step: a gentle compressor, the loudness of the standard ITU-R BS.1770, and a peak limit."""

import numpy as np

from .dsp import RATE, fade, gain, high_pass, seconds, shape_spectrum

BLOCK = 256


def _k_weight(freqs: np.ndarray) -> np.ndarray:
    """How the standard hears: less bass, a little more treble. The numbers are for 48 kHz."""
    z = np.exp(-2j * np.pi * freqs / 48000)

    def biquad(b, a):
        return (b[0] + b[1] * z + b[2] * z * z) / (1 + a[0] * z + a[1] * z * z)

    shelf = biquad((1.53512485958697, -2.69169618940638, 1.19839281085285), (-1.69065929318241, 0.73248077421585))
    pass_high = biquad((1.0, -2.0, 1.0), (-1.99004745483398, 0.99007225036621))
    return np.abs(shelf * pass_high)


def loudness(signal: np.ndarray) -> float:
    """The integrated loudness in LUFS. Silence and very quiet parts do not count."""
    heard = shape_spectrum(np.atleast_2d(signal), _k_weight)
    power = np.concatenate([[0], np.cumsum(np.sum(heard**2, axis=0))])
    size, hop = min(seconds(0.4), len(power) - 1), seconds(0.1)
    starts = np.arange(0, len(power) - size, hop)
    blocks = (power[starts + size] - power[starts]) / size + 1e-15
    scale = -0.691 + 10 * np.log10(blocks)
    kept = blocks[scale > -70]
    if len(kept) == 0:
        return -70.0
    gate = -0.691 + 10 * np.log10(kept.mean()) - 10
    return float(-0.691 + 10 * np.log10(blocks[scale > max(gate, -70)].mean()))


def compress(signal: np.ndarray, threshold: float = -24, ratio: float = 2.0) -> np.ndarray:
    """Brings loud and soft moments a little closer, slowly, so nobody hears it work."""
    blocks = signal.shape[-1] // BLOCK + 1
    padded = np.pad(signal, ((0, 0), (0, blocks * BLOCK - signal.shape[-1])))
    power = np.mean(padded.reshape(2, blocks, BLOCK) ** 2, axis=(0, 2))
    now, curve = 1e-9, np.zeros(blocks)
    fast, slow = np.exp(-BLOCK / RATE / 0.030), np.exp(-BLOCK / RATE / 0.350)
    for index, value in enumerate(power):
        keep = fast if value > now else slow
        now = keep * now + (1 - keep) * value
        over = 10 * np.log10(now + 1e-12) - threshold
        # A soft knee of 8 dB.
        over = 0 if over < -4 else (over + 4) ** 2 / 16 if over < 4 else over
        curve[index] = -over * (1 - 1 / ratio)
    places = (np.arange(blocks) + 0.5) * BLOCK
    return signal * gain(np.interp(np.arange(signal.shape[-1]), places, curve))


def peaks(signal: np.ndarray, block: int = 64) -> np.ndarray:
    """The true peak of each block: the highest point of the wave between the samples too."""
    count = signal.shape[-1]
    result = np.zeros(count // block + 1)
    chunk = 1 << 16
    for start in range(0, count, chunk):
        a, b = max(0, start - 256), min(count, start + chunk + 256)
        piece = np.pad(signal[..., a:b], ((0, 0), (0, (-(b - a)) % 512)))
        size = piece.shape[-1]
        fine = np.fft.irfft(np.fft.rfft(piece), size * 4) * 4
        high = np.max(np.abs(fine), axis=0)[(start - a) * 4 : (min(start + chunk, count) - a) * 4]
        high = np.pad(high, (0, (-len(high)) % (block * 4))).reshape(-1, block * 4).max(axis=1)
        result[start // block : start // block + len(high)] = high
    return result


def limit(signal: np.ndarray, ceiling: float = -2.0) -> np.ndarray:
    """Turns single peaks down before they come, with no distortion."""
    need = np.minimum(1, gain(ceiling) / (peaks(signal) + 1e-9))
    wide = 6
    padded = np.pad(need, wide, mode="edge")
    lowest = np.min([padded[i : i + len(need)] for i in range(2 * wide + 1)], axis=0)
    window = np.hanning(2 * wide + 1)
    smooth = np.convolve(np.pad(lowest, wide, mode="edge"), window / window.sum(), mode="valid")
    return signal * np.interp(np.arange(signal.shape[-1]), (np.arange(len(need)) + 0.5) * 64, smooth)


def finish(signal: np.ndarray, target: float, start: float = 0.005, end: float = 1.5) -> np.ndarray:
    # A little air on top, as an engineer adds it: +3 dB, far above the notes.
    signal = shape_spectrum(signal, lambda f: high_pass(f, 32, 2) * gain(3 * high_pass(f, 3000, 1)))
    signal = signal * gain(-18 - loudness(signal))
    signal = fade(compress(signal), start, end)
    for _ in range(2):
        signal = limit(signal * gain(target - loudness(signal)))
    # Cut the end that nobody can hear.
    heard = np.flatnonzero(np.max(np.abs(signal), axis=0) > gain(-72))
    return fade(signal[:, : heard[-1] + 1], 0.001, 0.05)
