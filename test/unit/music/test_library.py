"""The pieces of each civilization as one row: `MusicLibrary.cs` plays them in a circle."""

import re
import unittest

import numpy as np
import support

from perform import Clock
from score import Event, Score, parse

LIBRARY = support.MUSIC.parents[1] / "src" / "Game" / "Audio" / "MusicLibrary.cs"


def names() -> dict[str, list[str]]:
    rows = re.findall(r'\["([a-z]+)"\] = \[([^\]]+)\]', LIBRARY.read_text(encoding="utf-8"))
    return {name: re.findall(r'"([a-z]+)"', pieces) for name, pieces in rows}


def text(civilization: str, piece: str) -> str:
    return (support.MUSIC / "scores" / civilization / f"{piece}.score").read_text(encoding="utf-8")


def tones(score: Score, place: int) -> list[Event]:
    """The notes of the first (0) or the last (-1) section with music, in the order of time."""
    section = [section for section in score.sections if section.events][place]
    return sorted((e for line in section.events.values() for e in line if e.pitches), key=lambda e: e.at)


def classes(events: list[Event]) -> set[tuple[int, int]]:
    """The names of the notes, with no octave."""
    return {(step % 7, mark) for event in events for step, mark in event.pitches}


class Library(unittest.TestCase):
    pieces = {name: [parse(text(name, piece)) for piece in row] for name, row in names().items()}

    def test_the_four_civilizations_have_four_pieces_each(self):
        self.assertEqual({name: len(row) for name, row in self.pieces.items()},
                         {"roman": 4, "egyptian": 4, "greek": 4, "carthaginian": 4})

    def test_each_score_writes_the_file_that_the_library_plays(self):
        for name, row in names().items():
            self.assertEqual([score.output for score in self.pieces[name]], [f"Music/{name}/{piece}" for piece in row])

    def test_the_end_of_a_piece_holds_the_first_note_of_the_next_one(self):
        for name, row in self.pieces.items():
            for piece, after in zip(row, [*row[1:], row[0]]):
                first = tones(after, 0)
                lowest = min((e for e in first if e.at == first[0].at), key=lambda e: min(e.pitches))
                last = tones(piece, -1)
                end = [e for e in last if e.at + e.beats > last[-1].at]
                start = min(lowest.pitches)
                self.assertIn((start[0] % 7, start[1]), classes(end), f"{name}: {piece.title} to {after.title}")

    def test_no_piece_is_too_short_or_too_long(self):
        for name, row in self.pieces.items():
            # Rome came before the rule of 2.5 minutes, and its scores must not change.
            shortest = 135 if name == "roman" else 150
            for piece in row:
                length = Clock(piece, np.random.default_rng([piece.seed, 7])).times[-1] + piece.tail
                self.assertGreater(length, shortest, f"{name}: {piece.title}")
                self.assertLess(length, 240, f"{name}: {piece.title}")

    def test_no_piece_opens_with_the_instruments_of_another_civilization(self):
        openings: dict[frozenset[str], str] = {}
        for name, row in self.pieces.items():
            for piece in row:
                clock = Clock(piece, np.random.default_rng([piece.seed, 7]))
                first = next(section for section in piece.sections if section.events)
                heard = frozenset(piece.parts[part].instrument for part, line in first.events.items()
                                  if any(clock.at(event.at) < 10 for event in line))
                self.assertEqual(openings.setdefault(heard, name), name, f"{piece.title}: {sorted(heard)}")

    def test_each_theme_has_another_mode(self):
        modes = {re.search(r"^mode +[a-g] +(.+)$", text(name, row[0]), re.MULTILINE)[1] for name, row in names().items()}
        self.assertEqual(len(modes), len(self.pieces))


if __name__ == "__main__":
    unittest.main()
