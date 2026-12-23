// The parts of `bun run benchmark` that need no game.

/** The game prints one line `BENCHMARK {…}`. The answer is null when that line is missing. */
export function benchmarkResult(output: string): unknown {
  const line = /^BENCHMARK (\{.*\})\s*$/m.exec(output);
  return line?.[1] === undefined ? null : JSON.parse(line[1]);
}

/** Godot writes a large file with all frames and the sound. Then ffmpeg makes the small video from it. */
export function movieSteps(file: string, large: string, options: string[]) {
  return {
    // Godot takes the size of a video only from `window/size/viewport_width.movie` in project.godot.
    godot: [
      ...["--write-movie", large, "--fixed-fps", "30"],
      ...["--", "--benchmark=1", "--size=1920x1080", ...options],
    ],
    ffmpeg: [
      ...["-y", "-loglevel", "error", "-i", large],
      // The first 3 seconds are dark, because the game loads.
      ...[
        "-ss",
        "3",
        "-af",
        "afade=t=in:st=3:d=1,afade=t=out:st=59:d=2,loudnorm=I=-18:TP=-2",
        "-ar",
        "48000",
      ],
      // The highest rate keeps a minute under 80 MB.
      ...["-c:v", "libx264", "-preset", "slow", "-crf", "22", "-maxrate", "9M", "-bufsize", "18M"],
      ...["-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", file],
    ],
  };
}
