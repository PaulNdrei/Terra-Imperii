"""Builds the music and the sounds. `bun run music [name]` starts it.

Each score in `scores/` becomes one file, and `recipes.py` makes the sounds of nature and work.
"""

import argparse
import os
import subprocess
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

# One thread for each piece: many processes with many threads each would only wait for each other.
os.environ.setdefault("OPENBLAS_NUM_THREADS", "1")

import numpy as np

from perform import perform
from recipes import RECIPES
from score import parse
from synth.dsp import RATE
from synth.master import loudness, peaks

HERE = Path(__file__).parent
TARGET = HERE.parents[1] / "src" / "Game" / "Audio"


def save(sound: np.ndarray, file: Path, quality: float) -> None:
    file.parent.mkdir(parents=True, exist_ok=True)
    channels = str(np.atleast_2d(sound).shape[0])
    raw = np.atleast_2d(sound).T.astype("<f4").tobytes()
    # The exact flags give the same bytes for the same sound, so git shows only real changes.
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(RATE), "-ac", channels, "-i", "-",
                    "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:a", "+bitexact",
                    "-c:a", "libvorbis", "-q:a", str(quality), str(file)], input=raw, check=True)


def build(name: str, target: Path, show_parts: bool) -> str:
    score_file = next(HERE.glob(f"scores/*/{name}.score"), None)
    if score_file is None:
        output, sounds = f"Sounds/{name}", RECIPES[name]()
        for index, sound in enumerate(sounds, 1):
            suffix = f"-{index}" if len(sounds) > 1 else ""
            save(sound, target / f"{output}{suffix}.ogg", 4)
        return f"{output}: {len(sounds)} files, {sum(s.shape[-1] for s in sounds) / RATE:.1f} s"
    score = parse(score_file.read_text(encoding="utf-8"))
    parts: dict[str, np.ndarray] | None = {} if show_parts else None
    sound = perform(score, parts)
    save(sound, target / f"{score.output}.ogg", 4.5)
    text = (f"{score.output}: {sound.shape[-1] / RATE:.1f} s, {loudness(sound):.1f} LUFS, "
            f"peak {20 * np.log10(peaks(sound).max()):.1f} dB")
    for part, alone in (parts or {}).items():
        text += f"\n    {part:9} {loudness(alone):6.1f} LUFS"
    return text


def main() -> int:
    names = sorted([file.stem for file in HERE.glob("scores/*/*.score")] + list(RECIPES))
    reader = argparse.ArgumentParser(description="Builds the music and the sounds.")
    reader.add_argument("names", nargs="*", metavar="name", help=", ".join(names))
    reader.add_argument("--parts", action="store_true", help="also show the loudness of each instrument")
    reader.add_argument("--target", type=Path, default=TARGET, help="write to another folder")
    options = reader.parse_args()
    if unknown := set(options.names) - set(names):
        print(f"Unknown: {', '.join(sorted(unknown))}. Choose from: {', '.join(names)}", file=sys.stderr)
        return 2
    chosen = options.names or names
    with ProcessPoolExecutor() as workers:
        jobs = [workers.submit(build, name, options.target, options.parts) for name in chosen]
        for job in jobs:
            print(job.result(), flush=True)
    return 0


if __name__ == "__main__":
    sys.exit(main())
