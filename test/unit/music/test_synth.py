import unittest

import numpy as np
from support import cents

from perform import perform
from score import parse
from synth import choir, percussion, strings, winds
from synth.dsp import RATE
from synth.master import loudness, peaks


def fundamental(sound: np.ndarray, near: float) -> float:
    """The frequency of the strongest line within a half tone of `near`."""
    mono = sound if sound.ndim == 1 else sound.sum(axis=0)
    size = 1 << 19
    lines = np.abs(np.fft.rfft(mono * np.hanning(len(mono)), size))
    low, high = (int(near * side * size / RATE) for side in (0.97, 1.03))
    peak = low + int(np.argmax(lines[low:high]))
    a, b, c = np.log(lines[peak - 1 : peak + 2])
    return (peak + 0.5 * (a - c) / (a - 2 * b + c)) * RATE / size


class InTune(unittest.TestCase):
    def test_each_string_is_in_tune(self):
        for voice, notes in ((strings.LYRE, (147, 294, 587)), (strings.KITHARA, (73.4, 147, 330))):
            for freq in notes:
                found = fundamental(strings.pluck(voice, freq, -3, 2.0, np.random.default_rng(1)), freq)
                self.assertLess(abs(cents(found, freq)), 4, freq)

    def test_each_breath_and_voice_is_in_tune(self):
        for name, freq in (("AULOS", 294), ("FLUTE", 587), ("CORNU", 147), ("TUBA", 294)):
            tone = winds.blow(getattr(winds, name), [winds.Tone(0, 1.6, freq, -3)], np.random.default_rng(1))
            self.assertLess(abs(cents(fundamental(tone, freq), freq)), 12, name)
        self.assertLess(abs(cents(fundamental(choir.sing(147, -6, 1.5, np.random.default_rng(1)), 147), 147)), 15)


class Sound(unittest.TestCase):
    def test_a_stroke_starts_and_ends_in_silence(self):
        rng = np.random.default_rng(3)
        for sound in (strings.pluck(strings.LYRE, 220, 0, 1, rng), percussion.drum("dum", 0, rng)):
            self.assertLess(np.max(np.abs(sound[[0, -1]])), 0.002)

    def test_a_piece_is_the_same_each_time_and_does_not_clip(self):
        score = parse(
            "output x\nmode d dorian\ntempo 120\nloudness -16\ntail 1\n"
            "part lyre lyre\npart pipe aulos\npart drum drum\n"
            "section one 4\n  lyre d4:1' a4+d5:3\n  pipe f a4:2 b4:2\n  drum ff dum:2 tek:2\n"
        )
        first, second = perform(score), perform(score)
        self.assertTrue(np.array_equal(first, second))
        self.assertLess(peaks(first).max(), 10 ** (-1 / 20))
        self.assertAlmostEqual(loudness(first), -16, delta=0.5)
        # A few seconds of low drum waves never have a mean of exactly zero.
        self.assertLess(abs(first.mean()), 5e-4)


if __name__ == "__main__":
    unittest.main()
