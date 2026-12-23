"""Pitch names to frequencies.

The tuning is Pythagorean: each fifth is an exact 3/2, as ancient writers describe it. A drone with a
fifth then stands still, with no slow beat. The A above middle C is 440 Hz in every piece, so one
piece can end on a note that starts the next one.
"""

import re

LETTERS = "cdefgab"
FIFTHS_FROM_A = {"f": -4, "c": -3, "g": -2, "d": -1, "a": 0, "e": 1, "b": 2}
SHARP_ORDER = "fcgdaeb"
# How many fifths the key signature moves, compared with the white keys, for each mode on C.
MODE_SHIFT = {"ionian": 0, "dorian": -2, "phrygian": -4, "lydian": 1, "mixolydian": -1, "aeolian": -3}
FIFTHS_FROM_C = {"f": -1, "c": 0, "g": 1, "d": 2, "a": 3, "e": 4, "b": 5}

_NAME = re.compile(r"^([a-g])(#|b|=)?(\d)$")


def signature(tonic: str, mode: str) -> dict[str, int]:
    """The accidental of each letter: +1 for a sharp, -1 for a flat, 0 for a white key."""
    if mode not in MODE_SHIFT or tonic not in tuple(LETTERS):
        raise ValueError(f"Unknown mode: {tonic} {mode}")
    count = FIFTHS_FROM_C[tonic] + MODE_SHIFT[mode]
    marks = dict.fromkeys(LETTERS, 0)
    for letter in SHARP_ORDER[: max(count, 0)]:
        marks[letter] = 1
    for letter in SHARP_ORDER[::-1][: max(-count, 0)]:
        marks[letter] = -1
    return marks


def parse_pitch(text: str, marks: dict[str, int]) -> tuple[int, int]:
    """A name such as `f4`, `f#4` or `f=4` (white key) to (step, accidental). One step is one letter."""
    match = _NAME.match(text)
    if not match:
        raise ValueError(f"Not a pitch: {text}")
    letter, accidental, octave = match.groups()
    step = int(octave) * 7 + LETTERS.index(letter)
    return step, marks[letter] if accidental is None else {"#": 1, "b": -1, "=": 0}[accidental]


def frequency(step: int, accidental: int) -> float:
    """The frequency in hertz."""
    octave, index = divmod(step, 7)
    fifths = FIFTHS_FROM_A[LETTERS[index]] + 7 * accidental
    ratio = 1.5**fifths
    # Fold the chain of fifths into the octave of the letter, near its tempered place.
    semitone = [0, 2, 4, 5, 7, 9, 11][index] + accidental + 12 * (octave - 4) - 9
    target = 2.0 ** (semitone / 12)
    while ratio < target * 0.75:
        ratio *= 2
    while ratio > target * 1.5:
        ratio /= 2
    return 440.0 * ratio
