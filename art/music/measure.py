"""Measures instruments and pieces, because an agent cannot hear them.

`python art/music/measure.py instruments` checks each instrument over its range.
`python art/music/measure.py <file.ogg> ...` checks finished files. `--pictures <folder>` also draws
the spectrogram and the wave.
`python art/music/measure.py <file.score> ...` counts notes and rests.
"""

import re
import subprocess
import sys
from pathlib import Path

import numpy as np

from score import parse
from synth import choir, hands, strings, winds
from synth.dsp import RATE

BANDS = [(20, 80), (80, 250), (250, 800), (800, 2000), (2000, 5000), (5000, 10000), (10000, 20000)]
# The instruments that carry a tune. The others hold the harmony or the beat,
# but a part with the name `song` always has the tune: in Greece it is a kithara.
TUNES = {"lyre", "aulos", "flute", "cornu", "long-flute", "clarinet", "kinnor", "voices"}


def spectrum(mono: np.ndarray) -> tuple[np.ndarray, np.ndarray]:
    """The mean power for each frequency."""
    size = 8192
    frames = np.lib.stride_tricks.sliding_window_view(np.pad(mono, (0, size)), size)[:: size // 2]
    power = np.zeros(size // 2 + 1)
    for start in range(0, len(frames), 256):
        power += np.sum(np.abs(np.fft.rfft(frames[start : start + 256] * np.hanning(size))) ** 2, axis=0)
    return np.fft.rfftfreq(size, 1 / RATE), power


def pitch_error(sound: np.ndarray, freq: float) -> float:
    size = 1 << 19
    lines = np.abs(np.fft.rfft(sound * np.hanning(len(sound)), size))
    low, high = int(freq * 0.97 * size / RATE), int(freq * 1.03 * size / RATE)
    return 1200 * np.log2((low + np.argmax(lines[low:high])) * RATE / size / freq)


def decay_time(sound: np.ndarray) -> float:
    """The seconds to fall by 60 dB, from the slope between -3 and -25 dB."""
    size = RATE // 20
    blocks = sound[: len(sound) // size * size].reshape(-1, size)
    db = 10 * np.log10(np.mean(blocks**2, axis=1) + 1e-12)
    top = int(np.argmax(db))
    db = db[top:] - db[top]
    inside = np.flatnonzero((db < -3) & (db > -25))
    if len(inside) < 3:
        return 0.0
    return float(-60 / np.polyfit(inside * size / RATE, db[inside], 1)[0])


def instruments() -> None:
    print("instrument     Hz  cents   T60 s  center soft/loud Hz  2-5 kHz loud")
    for name, voice, notes in [
        ("lyre", strings.LYRE, (147, 220, 330, 440, 660)),
        ("kithara", strings.KITHARA, (73, 110, 147, 220, 330)),
        ("harp", strings.HARP, (73, 110, 147, 220, 330)),
        ("kinnor", strings.KINNOR, (165, 220, 330, 440, 660)),
        ("aulos", winds.AULOS, (196, 294, 440, 660)),
        ("flute", winds.FLUTE, (294, 440, 660, 990)),
        ("long-flute", winds.LONG_FLUTE, (294, 440, 660)),
        ("clarinet", winds.CLARINET, (147, 220, 294, 440, 660)),
        ("cornu", winds.CORNU, (73, 110, 147, 220, 294)),
        ("tuba", winds.TUBA, (147, 220, 294, 440)),
        ("choir", 6, (98, 147, 220, 330)),
        ("voices", 3, (220, 330, 440, 587)),
    ]:
        for freq in notes:
            sounds = []
            for loud in (-12, 1):
                rng = np.random.default_rng(5)
                if isinstance(voice, strings.Strings):
                    sound = strings.pluck(voice, freq, loud, 6, rng)
                elif isinstance(voice, int):
                    sound = choir.sing(freq, loud, 3, rng, voice).sum(axis=0)
                else:
                    sound = winds.blow(voice, [winds.Tone(0, 3, freq, loud)], rng)
                sounds.append(sound)
            centers = []
            for sound in sounds:
                freqs, power = spectrum(sound)
                centers.append(np.sum(freqs * power) / np.sum(power))
            share = 10 * np.log10(np.sum(power[(freqs > 2000) & (freqs < 5000)]) / np.sum(power))
            ring = f"{decay_time(sounds[1]):6.1f}" if isinstance(voice, strings.Strings) else "     -"
            print(f"{name:10} {freq:6} {pitch_error(sounds[1], freq):+6.1f}  {ring}"
                  f"  {centers[0]:9.0f} {centers[1]:9.0f}  {share:9.0f} dB")
    for hit in ("clap", "pat"):
        freqs, power = spectrum(hands.clap(hit, 1, np.random.default_rng(5)))
        share = 10 * np.log10(np.sum(power[(freqs > 2000) & (freqs < 5000)]) / np.sum(power))
        print(f"hands {hit:29} {np.sum(freqs * power) / np.sum(power):19.0f}  {share:9.0f} dB")


def read(file: Path) -> np.ndarray:
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", str(file), "-f", "f32le", "-ac", "2", "-ar", str(RATE), "-"],
                         check=True, capture_output=True).stdout
    return np.frombuffer(raw, dtype="<f4").reshape(-1, 2).T.astype(float)


def loudness_of(file: Path) -> tuple[float, float, float]:
    """Loudness in LUFS, its range in LU and the true peak in dB, from ffmpeg and not from our own code."""
    text = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-i", str(file), "-af", "ebur128=peak=true",
                           "-f", "null", "-"], check=True, capture_output=True, text=True).stderr
    summary = text[text.rindex("Summary:") :]
    found = [re.search(rf"{key}:\s+(-?[\d.]+|-inf)", summary)[1] for key in ("I", "LRA", "Peak")]
    return float(found[0]), float(found[1]), float(found[2])


def clicks(mono: np.ndarray) -> int:
    """Jumps in the wave that are far stronger than the sound around them."""
    jump = np.abs(np.diff(mono, 3))
    size = 441
    blocks = jump[: len(jump) // size * size].reshape(-1, size)
    top, normal = blocks.max(axis=1), np.sqrt(np.mean(blocks**2, axis=1))
    return int(np.sum((top > 12 * normal) & (top > 0.01)))


def density(file: Path) -> str:
    """How full a score is: new notes in a minute, and the share of beats in which no tune plays."""
    score = parse(file.read_text(encoding="utf-8"))
    beats = sum(section.beats for section in score.sections)
    tunes = {name for name, part in score.parts.items() if part.instrument in TUNES or name == "song"}
    notes, busy = 0, 0.0
    for section in score.sections:
        notes += len({round(e.at, 2) for line in section.events.values() for e in line})
        halves = np.arange(0.25, section.beats, 0.5)
        plays = [any(e.at <= h < e.at + e.beats for name in tunes for e in section.events.get(name, [])) for h in halves]
        busy += sum(plays) / 2
    return f"{file.stem:22} {notes / beats * score.tempo:5.0f} notes/min   {100 - 100 * busy / beats:3.0f}% of the beats have no tune"


def files(names: list[str], pictures: Path | None) -> None:
    print("file                      s   LUFS   LRA  peak  DC      clicks quiet%  "
          + " ".join(f"{low}-" for low, _ in BANDS))
    for name in names:
        file = Path(name)
        sound = read(file)
        mono = sound.mean(axis=0)
        loud, wide, peak = loudness_of(file)
        freqs, power = spectrum(mono)
        shares = [10 * np.log10(np.sum(power[(freqs >= a) & (freqs < b)]) / np.sum(power) + 1e-12) for a, b in BANDS]
        length = len(mono) / RATE
        blocks = mono[: len(mono) // 4410 * 4410].reshape(-1, 4410)
        db = 20 * np.log10(np.sqrt(np.mean(blocks**2, axis=1)) + 1e-9)
        quiet = 100 * np.mean(db < np.percentile(db, 90) - 18)
        print(f"{file.stem:22} {length:6.1f} {loud:6.1f} {wide:5.1f} {peak:5.1f} {np.abs(sound.mean(axis=1)).max():.5f}"
              f" {clicks(mono):5} {quiet:7.0f}   "
              + " ".join(f"{share:4.0f}" for share in shares))
        if pictures:
            pictures.mkdir(parents=True, exist_ok=True)
            for kind, graph in (("spectrum", "showspectrumpic=s=1500x600:legend=1:stop=8000:scale=log:drange=90"),
                                ("wave", "showwavespic=s=1500x300:split_channels=1")):
                subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(file), "-lavfi", graph, "-frames:v", "1",
                                str(pictures / f"{file.stem}-{kind}.png")], check=True)


if __name__ == "__main__":
    words = sys.argv[1:]
    if words == ["instruments"]:
        instruments()
    else:
        folder = Path(words[words.index("--pictures") + 1]) if "--pictures" in words else None
        for word in words:
            if word.endswith(".score"):
                print(density(Path(word)))
        if songs := [word for word in words if word.endswith(".ogg")]:
            files(songs, folder)
