"""The space around the players: a generated impulse response, as of a stone hall that opens to a garden."""

import numpy as np

from .dsp import RATE, bell, high_pass, low_pass, seconds, shape_spectrum


def impulse(rng, length: float = 2.3, dark: float = 3800, early: float = 1.0) -> np.ndarray:
    """The answer of the room to one clap, for each ear. `length` is the time to fall by 60 dB."""
    count = seconds(length * 1.25)
    time = np.arange(count) / RATE
    result = np.zeros((2, count))
    # High sounds die first, because air and plants take them.
    bands = [(125, 1.05), (250, 1.08), (500, 1.0), (1000, 0.88), (2000, 0.66), (4000, 0.42), (8000, 0.24)]
    for ear in range(2):
        for center, share in bands:
            noise = shape_spectrum(rng.normal(0, 1, count), lambda f, c=center: bell(f, c, 0.42))
            result[ear] += noise * 10 ** (-3 * time / (length * share)) * low_pass(center, dark, 1)
    build = 1 - np.exp(-np.maximum(time - 0.022, 0) / 0.018)  # The echoes need time to become dense.
    result *= build
    result /= np.sqrt(np.sum(result**2) / 2)
    # The first echoes come from the walls and the floor, one by one.
    for _ in range(14):
        at = seconds(0.009 + 0.065 * rng.uniform() ** 1.3)
        for ear in range(2):
            place = at + int(rng.integers(-22, 23))
            result[ear, place : place + 3] += (
                np.array([0.25, 0.5, 0.25]) * rng.choice([-1, 1]) * 0.17 * early * np.exp(-at / RATE / 0.05)
            )
    return shape_spectrum(result, lambda f: high_pass(f, 140, 1) * low_pass(f, 7000, 1))


def convolve(signal: np.ndarray, answer: np.ndarray) -> np.ndarray:
    count = signal.shape[-1]
    size = 1 << int(np.ceil(np.log2(count + answer.shape[-1])))
    return np.fft.irfft(np.fft.rfft(signal, size) * np.fft.rfft(answer, size), size)[..., :count]
