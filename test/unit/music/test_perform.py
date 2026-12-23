import unittest
from pathlib import Path

import numpy as np
import support
from support import cents

from harmony import clashes
from perform import Clock, _free, _ornament, held, part_notes
from score import Event, parse

HEAD = "output x\nmode d dorian\ntempo 60\npart lyre lyre\npart low kithara\npart choir choir\n"


def played(text: str, part: str = "lyre"):
    score = parse(HEAD + text)
    return score, part_notes(score, score.parts[part], Clock(score, np.random.default_rng(1)))


class Time(unittest.TestCase):
    def test_a_section_starts_after_the_one_before(self):
        _, notes = played("section one 4\n  lyre d4:1\nsection two 4\n  lyre e4:1\n")
        self.assertAlmostEqual(notes[1].start - notes[0].start, 4, delta=0.3)

    def test_a_slow_end_makes_a_section_longer(self):
        ends = []
        for option in ("", " slow 4"):
            score = parse(f"{HEAD}section one 8{option}\n  lyre d4:1\n")
            ends.append(Clock(score, np.random.default_rng(1)).times[-1])
        self.assertGreater(ends[1], ends[0] + 0.4)


class Notes(unittest.TestCase):
    def test_an_ornament_is_several_notes_that_fill_the_same_time(self):
        for mark, first in (("'", "e4"), (",", "c4"), ("%", "d4")):
            score, (note, *_) = played(f"section one 4\n  lyre d4:2{mark} {first}:1\n")
            small = _ornament(note, score)
            other = part_notes(score, score.parts["lyre"], Clock(score, np.random.default_rng(1)))[1]
            self.assertGreaterEqual(len(small), 2, mark)
            self.assertAlmostEqual(cents(small[0][2], other.freqs[0]), 0, msg=mark)
            self.assertAlmostEqual(small[-1][2], note.freqs[0])
            self.assertAlmostEqual(sum(length for _, length, _ in small), note.length)

    def test_a_free_player_never_plays_through_a_written_rest(self):
        written = [Event(0, 1, ((29, 0),), loose=True), Event(2.5, 0.5, ((30, 0),), loose=True)]
        for seed in range(20):
            free = _free(written, np.random.default_rng(seed))
            self.assertEqual([(e.at, e.beats) for e in free], [(0, 1), (2.5, 0.5)])

    def test_the_next_step_stops_a_string_in_any_octave(self):
        _, notes = played("section one 8\n  lyre c4:1 b2:1 e4:1\n")
        self.assertLess(held(notes, 0, 6), 1.6)
        self.assertEqual(held(notes, 2, 6), 6)


class Harmony(unittest.TestCase):
    def test_a_long_half_step_is_found_and_a_fifth_is_not(self):
        wrong = clashes(parse(f"{HEAD}section one 4\n  lyre c4:2\n  choir b3:4\n"))
        self.assertEqual([(clash.half_step, clash.text) for clash in wrong], [(True, "lyre c4 / choir b3")])
        self.assertEqual(clashes(parse(f"{HEAD}section one 4\n  lyre d4:2\n  choir g3:4\n")), [])

    def test_no_score_holds_a_half_step_for_long(self):
        files = sorted(support.MUSIC.glob("scores/*/*.score"))
        self.assertGreater(len(files), 3)
        for file in files:
            long = [c for c in clashes(parse(Path(file).read_text(encoding="utf-8")), 0.9) if c.half_step]
            self.assertEqual(long, [], file.stem)


if __name__ == "__main__":
    unittest.main()
