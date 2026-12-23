import math
import unittest

from support import cents
from pitch import frequency, parse_pitch, signature
from score import DYNAMICS, ScoreError, parse

HEAD = "output x\nmode d dorian\npart lyre lyre pan -0.3\n"


def events(line: str, phrases: str = ""):
    return parse(f"{HEAD}{phrases}section one 16\n  lyre {line}\n").sections[0].events["lyre"]


class Pitch(unittest.TestCase):
    def test_a_fifth_is_pure_and_an_octave_is_double(self):
        white = signature("c", "ionian")
        d4, a4, d5 = (frequency(*parse_pitch(name, white)) for name in ("d4", "a4", "d5"))
        self.assertAlmostEqual(a4, 440)
        self.assertAlmostEqual(a4 / d4, 1.5)
        self.assertAlmostEqual(d5 / d4, 2)

    def test_each_note_stays_near_the_modern_piano(self):
        for name, semitones in (("c4", -9), ("f3", -16), ("b4", 2), ("f#4", -3), ("bb4", 1), ("e2", -29)):
            found = frequency(*parse_pitch(name, signature("c", "ionian")))
            self.assertLess(abs(cents(found, 440 * 2 ** (semitones / 12))), 15, name)

    def test_the_mode_gives_the_sharps_and_flats(self):
        self.assertEqual(signature("d", "dorian"), dict.fromkeys("cdefgab", 0))
        self.assertEqual(signature("a", "dorian")["f"], 1)
        self.assertEqual(signature("d", "phrygian")["b"], -1)


class Reading(unittest.TestCase):
    def test_notes_follow_each_other_and_rests_make_no_sound(self):
        found = events("d4:1.5 r:.5 | a4+d5:2'")
        self.assertEqual([(e.at, e.beats, len(e.pitches), e.marks) for e in found], [(0, 1.5, 1, ""), (2, 2, 2, "'")])

    def test_a_phrase_can_move_by_steps_of_the_mode_and_repeat(self):
        found = events("up^+1*2", "phrase up\n  d4:1 e4:1\n")
        self.assertEqual([e.at for e in found], [0, 1, 2, 3])
        self.assertEqual(found[0].pitches[0][0], events("e4:1")[0].pitches[0][0])

    def test_loudness_grows_along_a_ramp(self):
        found = events("p->f d4:1 d4:1 d4:1 d4:1 f d4:1")
        loud = [e.loud for e in found]
        self.assertEqual(loud[0], DYNAMICS["p"])
        self.assertEqual(loud, sorted(loud))
        self.assertTrue(math.isclose(loud[-1], DYNAMICS["f"]))

    def test_an_error_names_the_line(self):
        for bad, reason in (("h4:1", "Unknown word"), ("d4:17", "17 beats"), ("trumpet:1", "Not a pitch")):
            with self.assertRaisesRegex(ScoreError, f"line 5.*{reason}"):
                events(bad)


if __name__ == "__main__":
    unittest.main()
