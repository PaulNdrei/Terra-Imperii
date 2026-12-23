"""Plays a score: it turns beats into seconds, adds what a human adds, and mixes the instruments."""

import zlib
from dataclasses import dataclass, replace

import numpy as np

from pitch import frequency
from score import Event, Part, Score, Section
from synth import choir, hands, percussion, room, strings, winds
from synth.dsp import RATE, add, gain, pan, seconds, wander
from synth.master import finish

WINDS = {"aulos": winds.AULOS, "flute": winds.FLUTE, "cornu": winds.CORNU, "tuba": winds.TUBA,
         "long-flute": winds.LONG_FLUTE, "clarinet": winds.CLARINET}
STRINGS = {"lyre": (strings.LYRE, 4.5), "kithara": (strings.KITHARA, 6.5),
           "harp": (strings.HARP, 6.0), "kinnor": (strings.KINNOR, 3.5)}
CHOIRS = {"choir": 6, "voices": 3}  # How many people sing each note.
# One 0 dB note of each instrument is equally strong for a meter, but not for an ear.
BALANCE = {"kithara": -0.5, "choir": 0.0, "sistrum": -8.0, "cymbala": -5.0, "drum": 4.0, "cornu": 2.0,
           "hands": -4.0}
GRID = 16  # Points of the tempo curve for each beat.


class Clock:
    """Beats to seconds. The tempo breathes a little, and a phrase can slow down at its end."""

    def __init__(self, score: Score, rng) -> None:
        speeds = []
        for section in score.sections:
            beat = (np.arange(round(section.beats * GRID)) + 0.5) / GRID
            into = np.clip((beat - section.beats + section.slow) / max(section.slow, 1e-6), 0, 1)
            speeds.append(score.tempo * section.tempo * (1 - 0.30 * into**1.5 * (section.slow > 0)))
        speed = np.concatenate(speeds)
        speed = speed * (1 + 0.022 * wander(rng, len(speed), 0.12, GRID))
        self.times = np.concatenate([[0.0], np.cumsum(60 / speed / GRID)])

    def at(self, beat: float) -> float:
        return float(np.interp(beat * GRID, np.arange(len(self.times)), self.times))


@dataclass(frozen=True)
class Note:
    start: float
    length: float
    event: Event
    loud: float
    freqs: tuple[float, ...]


def _free(events: list[Event], rng) -> list[Event]:
    """Heterophony: a second player knows the same tune, but leaves out small notes and adds others."""
    result: list[Event] = []
    for event in events:
        if not event.loose:
            result.append(event)
        elif event.beats <= 0.5 and event.at % 1 > 0.01 and _joined(result, event) and rng.uniform() < 0.45:
            result[-1] = replace(result[-1], beats=event.at + event.beats - result[-1].at)
        elif event.beats >= 1 and not event.marks and rng.uniform() < 0.4:
            result.append(replace(event, marks="'" if rng.uniform() < 0.6 else ","))
        else:
            result.append(event)
    return result


def _notes(score: Score, part: Part, clock: Clock, rng) -> list[Note]:
    """All the notes of a part in seconds, with small human errors in time and loudness."""
    found: list[Note] = []
    begin = 0.0
    for section in score.sections:
        events = _free(section.events.get(part.name, []), rng)
        for run in _runs(events):
            first, last = run[0].at, run[-1].at + run[-1].beats
            for event in run:
                # A phrase rises to its middle and relaxes at its end.
                arch = 1.6 * np.sin(np.pi * (event.at - first + event.beats / 2) / (last - first)) - 0.8
                beat = 0.7 if abs(event.at - round(event.at)) < 0.01 else -0.7
                loud = event.loud + arch + beat + 2.5 * ("!" in event.marks) + float(np.clip(rng.normal(0, 0.8), -2, 2))
                late = float(np.clip(rng.normal(0, 0.008), -0.02, 0.02)) + 0.035 * event.loose
                start = clock.at(begin + event.at) + (late if event.at + begin > 0 else 0)
                length = clock.at(begin + event.at + event.beats) - clock.at(begin + event.at)
                freqs = tuple(frequency(*pitch) for pitch in event.pitches)
                found.append(Note(start, length * (0.5 if "_" in event.marks else 1), event, loud, freqs))
        begin += section.beats
    return found


def _joined(before: list[Event], event: Event) -> bool:
    """True when no rest stands between a note and the one before it."""
    return bool(before) and abs(before[-1].at + before[-1].beats - event.at) < 0.01


def part_notes(score: Score, part: Part, clock: Clock) -> list[Note]:
    return _notes(score, part, clock, _part_rng(score, part))


def _part_rng(score: Score, part: Part) -> np.random.Generator:
    return np.random.default_rng([score.seed, zlib.crc32(part.name.encode())])


def _runs(events: list[Event]) -> list[list[Event]]:
    """Splits a line where it rests."""
    runs: list[list[Event]] = []
    for event in events:
        if runs and _joined(runs[-1], event):
            runs[-1].append(event)
        else:
            runs.append([event])
    return runs


def _neighbor(note: Note, score: Score, steps: int) -> float:
    step = note.event.pitches[0][0] + steps
    return frequency(step, score.mode["cdefgab"[step % 7]])


def _ornament(note: Note, score: Score) -> list[tuple[float, float, float]]:
    """One written note to the small notes that a player really plays: (start, length, frequency)."""
    freq, marks = note.freqs[0], note.event.marks
    if "%" in marks:
        count = max(2, int(note.length * 0.6 / 0.105)) // 2 * 2
        small = [(note.start + i * 0.105, 0.105, _neighbor(note, score, 1) if i % 2 else freq) for i in range(count)]
        return [*small, (note.start + count * 0.105, note.length - count * 0.105, freq)]
    if "'" in marks or "," in marks:
        other = _neighbor(note, score, 1 if "'" in marks else -1)
        return [(note.start, 0.075, other), (note.start + 0.075, note.length - 0.075, freq)]
    return [(note.start, note.length, freq)]


def held(notes: list[Note], place: int, ring: float) -> float:
    """How long a string rings, in seconds. The left hand stops it when a later note is one step away,
    in any octave. Without this, all steps blur and an old chord rings into the next one."""
    note = notes[place]
    steps = [pitch[0] for pitch in note.event.pitches]
    for later in notes[place + 1 : place + 13]:
        near = any((step - pitch[0]) % 7 in (1, 6) for step in steps for pitch in later.event.pitches)
        if near and later.start > note.start + 0.1:
            return min(ring, later.start - note.start + 0.35)
    return ring


def choir_length(note: Note, after: Note | None) -> float:
    """Singers breathe one by one, so the choir holds its chord through a short rest of the others."""
    rest = after.start - note.start - note.length if after else 0
    return note.length + (rest if 0 < rest < 2.2 else 0)


def _play_strings(part: Part, notes: list[Note], score: Score, rng, out: np.ndarray) -> None:
    voice, ring = STRINGS[part.instrument]
    for place, note in enumerate(notes):
        rings = held(notes, place, ring)
        if len(note.freqs) > 1:  # The hand rolls a chord from the lowest string.
            step = rng.uniform(0.022, 0.040) * (2.2 if "/" in note.event.marks else 1)
            small = [(note.start + i * step, note.length, f) for i, f in enumerate(sorted(note.freqs))]
            loud = note.loud - 2.0 * np.log2(len(small))
        else:
            small, loud = _ornament(note, score), note.loud
        for index, (start, length, freq) in enumerate(small):
            # An ornament note is damped by the next one. Other strings ring on.
            short = len(note.freqs) == 1 and index < len(small) - 1
            time = length + 0.12 if short else length + 0.1 if "_" in note.event.marks else rings
            sound = strings.pluck(voice, freq, loud - 3 * short + rng.normal(0, 0.4), time, rng)
            # Low strings sit on one side of the player, high strings on the other.
            add(out, pan(sound, part.pan + 0.10 * np.log2(freq / 220)), seconds(start))


def _play_winds(part: Part, notes: list[Note], score: Score, rng, out: np.ndarray) -> None:
    voice = WINDS[part.instrument]
    breath: list[winds.Tone] = []
    begin, end = 0.0, -1.0
    for note in [*notes, None]:
        if breath and (note is None or note.start - end > 0.05 or "_" in note.event.marks):
            add(out, pan(winds.blow(voice, breath, rng), part.pan), seconds(begin))
            breath = []
        if note is None:
            break
        if not breath:
            begin = note.start
        for index, (start, length, freq) in enumerate(_ornament(note, score)):
            breath.append(winds.Tone(max(0.0, start - begin), length, freq, note.loud, "/" in note.event.marks, index > 0))
        end = note.start + note.length


def _stroke(part: Part, note: Note, rng) -> np.ndarray:
    hit = note.event.hit
    if part.instrument == "drum":
        return percussion.drum(hit, note.loud, rng)
    if part.instrument == "cymbala":
        return percussion.cymbala(hit, note.loud, rng)
    if part.instrument == "sistrum":
        return percussion.sistrum(note.loud, rng)
    if part.instrument == "hands":
        return hands.clap(hit, note.loud, rng)
    return percussion.knock(hit, note.loud, rng)


def play_part(score: Score, part: Part, clock: Clock, count: int) -> np.ndarray:
    rng = _part_rng(score, part)
    notes = _notes(score, part, clock, rng)
    out = np.zeros((2, count))
    if part.instrument in STRINGS:
        _play_strings(part, notes, score, rng, out)
    elif part.instrument in WINDS:
        _play_winds(part, notes, score, rng, out)
    elif part.instrument in CHOIRS:
        for note, after in zip(notes, [*notes[1:], None]):
            length = choir_length(note, after)
            for freq in note.freqs:
                sound = choir.sing(freq, note.loud - 2 * np.log2(len(note.freqs)), length, rng, CHOIRS[part.instrument])
                add(out, pan(sound, part.pan), seconds(max(0.0, note.start - 0.15)))
    else:
        for note in notes:
            add(out, pan(_stroke(part, note, rng), part.pan), seconds(note.start))
    return out * gain(part.level + BALANCE.get(part.instrument, 0.0))


def perform(score: Score, stems: dict[str, np.ndarray] | None = None) -> np.ndarray:
    """The whole piece in stereo, ready to save. `stems` receives each part alone."""
    rng = np.random.default_rng([score.seed, 7])
    clock = Clock(score, rng)
    count = seconds(float(clock.times[-1]) + score.tail)
    dry, sent = np.zeros((2, count)), np.zeros((2, count))
    for part in score.parts.values():
        sound = play_part(score, part, clock, count)
        if stems is not None:
            stems[part.name] = sound
        dry += sound * (1 - 0.4 * part.space)
        sent += sound * part.space * 0.8
    mixed = dry + room.convolve(sent, room.impulse(rng, 2.7, 4800))
    return finish(mixed, score.loudness, end=min(2.5, score.tail * 0.6))
