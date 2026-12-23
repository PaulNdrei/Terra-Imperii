"""Finds wrong harmony: long half steps and tritones between two parts that sound together.

`python art/music/harmony.py` checks every score. The ring of a string counts until it is 20 dB softer.
"""

import sys
from dataclasses import dataclass
from pathlib import Path

import numpy as np

from perform import CHOIRS, STRINGS, Clock, choir_length, held, part_notes
from score import INSTRUMENTS, Score, parse

SEMITONES = [0, 2, 4, 5, 7, 9, 11]
# The seconds that a string of 220 Hz needs to fall by 20 dB, from `measure.py instruments`.
AUDIBLE = {"lyre": 1.1, "kithara": 1.4, "harp": 1.4, "kinnor": 0.9}


@dataclass(frozen=True)
class Tone:
    part: str
    start: float
    end: float
    key: int
    name: str


@dataclass(frozen=True)
class Clash:
    where: str
    seconds: float
    half_step: bool  # If not, it is a tritone. That one can be a normal, tense chord.
    text: str


def _tones(score: Score, clock: Clock) -> list[Tone]:
    tones = []
    for part in score.parts.values():
        if isinstance(INSTRUMENTS[part.instrument], frozenset):
            continue
        notes = part_notes(score, part, clock)
        for place, note in enumerate(notes):
            for (step, mark), freq in zip(note.event.pitches, note.freqs):
                if part.instrument in STRINGS:
                    length = min(held(notes, place, STRINGS[part.instrument][1]),
                                 AUDIBLE[part.instrument] * (220 / freq) ** 0.55)
                elif part.instrument in CHOIRS:
                    length = choir_length(note, notes[place + 1] if place + 1 < len(notes) else None)
                else:
                    length = note.length
                key = 12 * (step // 7) + SEMITONES[step % 7] + mark
                name = "cdefgab"[step % 7] + {-1: "b", 0: "", 1: "#"}[mark] + str(step // 7)
                tones.append(Tone(part.name, note.start, note.start + length, key, name))
    return sorted(tones, key=lambda tone: tone.start)


def clashes(score: Score, shortest: float = 0.6) -> list[Clash]:
    """The clashes that last at least `shortest` seconds."""
    clock = Clock(score, np.random.default_rng([score.seed, 7]))
    tones, found = _tones(score, clock), []
    begins = np.cumsum([0.0] + [section.beats for section in score.sections])
    for index, one in enumerate(tones):
        for other in tones[index + 1 :]:
            if other.start >= one.end:
                break
            both = min(one.end, other.end) - other.start
            distance = abs(one.key - other.key) % 12
            if one.part == other.part or both < shortest or distance not in (1, 6, 11):
                continue
            beat = float(np.interp(other.start, clock.times, np.arange(len(clock.times)) / 16))
            place = min(int(np.searchsorted(begins, beat + 0.05, "right")) - 1, len(score.sections) - 1)
            found.append(Clash(f"{score.sections[place].name} beat {beat - begins[place]:.1f}", both, distance != 6,
                               f"{one.part} {one.name} / {other.part} {other.name}"))
    return found


if __name__ == "__main__":
    files = [Path(word) for word in sys.argv[1:]] or sorted((Path(__file__).parent / "scores").glob("*/*.score"))
    for file in files:
        found = clashes(parse(file.read_text(encoding="utf-8")))
        half = sum(clash.half_step for clash in found)
        print(f"{file.stem}: {half} half steps, {len(found) - half} tritones")
        for clash in sorted(found, key=lambda clash: (not clash.half_step, -clash.seconds)):
            print(f"    {'half step' if clash.half_step else 'tritone  '} {clash.seconds:.1f} s  {clash.where:18} {clash.text}")
