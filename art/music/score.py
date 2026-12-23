"""Reads a score. `AGENTS.md` in this folder describes the format."""

import re
from dataclasses import dataclass, field, replace

from pitch import parse_pitch, signature

DYNAMICS = {"ppp": -16.0, "pp": -12.0, "p": -8.5, "mp": -6.0, "mf": -3.0, "f": 0.0, "ff": 3.0}
HITS = {"dum", "tek", "ka", "roll", "clash", "touch", "shake", "tap", "wood", "stone"}
_NOTE = re.compile(r"^([a-g][#b=]?\d(?:\+[a-g][#b=]?\d)*|r|[a-z]+):(\d*\.?\d+)([',%/!_]*)$")
_CALL = re.compile(r"^([a-z][a-z0-9-]*)(~)?(?:\^([+-]\d+))?(?:\*(\d+))?$")
_RAMP = re.compile(r"^([pmf]+)->([pmf]+)$")


class ScoreError(ValueError):
    pass


@dataclass(frozen=True)
class Event:
    """One note, chord or stroke. `at` and `beats` count from the start of the section."""

    at: float
    beats: float
    pitches: tuple[tuple[int, int], ...] = ()
    hit: str = ""
    loud: float = -3.0
    marks: str = ""
    loose: bool = False  # Another player follows the same tune, freely (heterophony).


@dataclass(frozen=True)
class Part:
    name: str
    instrument: str
    pan: float = 0.0
    level: float = 0.0
    space: float = 0.3


@dataclass
class Section:
    name: str
    beats: float
    tempo: float = 1.0
    slow: float = 0.0  # The last beats, which slow down.
    events: dict[str, list[Event]] = field(default_factory=dict)


@dataclass
class Score:
    title: str = ""
    output: str = ""
    mode: dict[str, int] = field(default_factory=lambda: signature("c", "ionian"))
    tempo: float = 70.0
    loudness: float = -18.0
    seed: int = 1
    tail: float = 4.0
    parts: dict[str, Part] = field(default_factory=dict)
    sections: list[Section] = field(default_factory=list)


def _line(tokens: list[str], score: Score, phrases: dict[str, list[Event]]) -> tuple[list[Event], float]:
    """The events of one line of music, and its length in beats."""
    events: list[Event] = []
    at, loud = 0.0, DYNAMICS["mf"]
    marked = False
    ramp: tuple[int, float, float, float] | None = None  # first event, start, loudness from, to

    def close_ramp() -> None:
        nonlocal ramp
        if ramp is None:
            return
        first, start, low, high = ramp
        length = max(at - start, 1e-6)
        for index in range(first, len(events)):
            share = (events[index].at - start) / length
            events[index] = replace(events[index], loud=low + (high - low) * share)
        ramp = None

    for token in tokens:
        if token == "|":
            continue
        if token in DYNAMICS:
            close_ramp()
            loud, marked = DYNAMICS[token], True
        elif match := _RAMP.match(token):
            close_ramp()
            if match[1] not in DYNAMICS or match[2] not in DYNAMICS:
                raise ScoreError(f"Unknown loudness: {token}")
            ramp = (len(events), at, DYNAMICS[match[1]], DYNAMICS[match[2]])
            loud, marked = DYNAMICS[match[2]], True
        elif match := _NOTE.match(token):
            name, beats, marks = match[1], float(match[2]), match[3]
            if name in HITS:
                events.append(Event(at, beats, hit=name, loud=loud, marks=marks))
            elif name != "r":
                try:
                    pitches = tuple(parse_pitch(one, score.mode) for one in name.split("+"))
                except ValueError as error:
                    raise ScoreError(str(error)) from error
                events.append(Event(at, beats, pitches, loud=loud, marks=marks))
            at += beats
        elif (match := _CALL.match(token)) and match[1] in phrases:
            steps, times = int(match[3] or 0), int(match[4] or 1)
            source, length = phrases[match[1]]
            for _ in range(times):
                for event in source:
                    moved = tuple((step + steps, _mark(step + steps, score) if steps else mark)
                                  for step, mark in event.pitches)
                    # A mark of loudness before the name moves the whole phrase.
                    shift = loud - DYNAMICS["mf"] if marked else 0.0
                    events.append(replace(event, at=at + event.at, pitches=moved,
                                          loud=event.loud + shift, loose=bool(match[2])))
                at += length
        else:
            raise ScoreError(f"Unknown word: {token}")
    close_ramp()
    return events, at


def _mark(step: int, score: Score) -> int:
    return score.mode["cdefgab"[step % 7]]


def _options(words: list[str], where: str) -> dict[str, float]:
    if len(words) % 2:
        raise ScoreError(f"{where}: each option needs a value")
    return {words[i]: float(words[i + 1]) for i in range(0, len(words), 2)}


def parse(text: str) -> Score:
    score = Score()
    phrases: dict[str, tuple[list[Event], float]] = {}
    phrase: str | None = None
    section: Section | None = None
    for number, raw in enumerate(text.splitlines(), 1):
        line = raw.split(";")[0].rstrip()
        if not line.strip():
            continue
        try:
            words = line.split()
            if raw[0].isspace():
                if section is not None:
                    _add_line(score, section, words, phrases)
                elif phrase is not None:
                    before, length = phrases.get(phrase, ([], 0.0))
                    events, more = _line(words, score, phrases)
                    phrases[phrase] = (before + [replace(e, at=e.at + length) for e in events], length + more)
                else:
                    raise ScoreError("music outside a phrase or a section")
                continue
            phrase, section = None, None
            match words[0]:
                case "title":
                    score.title = " ".join(words[1:])
                case "output":
                    score.output = words[1]
                case "mode":
                    score.mode = signature(words[1], words[2])
                case "tempo" | "loudness" | "tail":
                    setattr(score, words[0], float(words[1]))
                case "seed":
                    score.seed = int(words[1])
                case "part":
                    score.parts[words[1]] = Part(words[1], words[2], **_options(words[3:], "part"))
                case "phrase":
                    phrase = words[1]
                    if phrase in phrases or phrase in DYNAMICS:
                        raise ScoreError(f"the name {phrase} is taken")
                case "section":
                    section = Section(words[1], float(words[2]), **_options(words[3:], "section"))
                    score.sections.append(section)
                case "silence":
                    score.sections.append(Section("silence", float(words[1])))
                case _:
                    raise ScoreError(f"unknown command {words[0]}")
        except (ValueError, IndexError, TypeError) as error:
            raise ScoreError(f"line {number}: {error}") from error
    if not score.output or not score.sections:
        raise ScoreError("a score needs an output and a section")
    return score


def _add_line(score: Score, section: Section, words: list[str], phrases: dict) -> None:
    name = words[0]
    if name not in score.parts:
        raise ScoreError(f"unknown part {name}")
    if name in section.events:
        raise ScoreError(f"the part {name} has two lines in {section.name}")
    events, length = _line(words[1:], score, phrases)
    if length > section.beats + 1e-6:
        raise ScoreError(f"{name} plays {length:g} beats, but {section.name} has {section.beats:g}")
    section.events[name] = events
