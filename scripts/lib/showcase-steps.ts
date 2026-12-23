// The commands that turn the video of the game into the files of the page.
import type { Item } from "./showcase-list.ts";

export const fadeSeconds = 0.8;
const lastFrame = 1 / 30;

/** The words for Godot. Each picture of the video is the same part of a second, also on a slow computer. */
export function gameWords(item: Item, movie: string, script: string, language: string | undefined): string[] {
  const words = ["--audio-driver", "Dummy", "--write-movie", movie, "--fixed-fps", "30", "--"];
  // The driver without sound gives a silent video, and only the trailer has sound.
  if (item.kind === "trailer") return [...words.slice(2), "--size=1920x1080", ...item.options];
  // A picture for each language shows the panels. Any other one shows only the world.
  const panels = language === undefined ? ["--panels=no"] : [`--language=${language}`];
  return [...words, `--robot=${script}`, ...panels, ...item.options];
}

export function pictureWords(item: Item, from: string, at: number, to: string): string[] {
  return [
    ...["-ss", at.toFixed(3), "-i", from, "-frames:v", "1"],
    ...["-vf", `scale=${item.width}:-2:flags=lanczos`],
    ...["-c:v", "libwebp", "-quality", `${item.quality}`, "-compression_level", "6", to],
  ];
}

export function shareWords(from: string, at: number, to: string): string[] {
  return [
    ...["-ss", at.toFixed(3), "-i", from, "-frames:v", "1"],
    ...["-vf", "scale=1200:-2:flags=lanczos,crop=1200:630", "-q:v", "4", to],
  ];
}

/** The last part of the video. Its last moments fade into the moments before its start, so nobody sees the cut. */
export function loopWords(item: Item, movie: string, length: number, to: string): string[] {
  const { seconds, rate } = item.video!;
  const start = length - lastFrame - seconds - fadeSeconds;
  if (start < 0)
    throw new Error(`The game gave ${length.toFixed(1)} s for the loop ${item.name}. It is too short.`);
  const filter = [
    `[0:v]scale=1280:720:flags=lanczos,fps=24,split[a][b]`,
    `[a]trim=0:${fadeSeconds},setpts=PTS-STARTPTS[start]`,
    `[b]trim=${fadeSeconds}:${(seconds + fadeSeconds).toFixed(2)},setpts=PTS-STARTPTS[rest]`,
    `[rest][start]xfade=transition=fade:duration=${fadeSeconds}:offset=${(seconds - fadeSeconds).toFixed(2)},format=yuv420p[v]`,
  ].join(";");
  return [
    ...["-ss", start.toFixed(3), "-i", movie, "-filter_complex", filter, "-map", "[v]", "-an"],
    ...["-c:v", "libx264", "-preset", "veryslow", "-crf", "24"],
    ...["-maxrate", `${rate}k`, "-bufsize", `${rate * 2}k`],
    ...["-map_metadata", "-1", "-movflags", "+faststart", to],
  ];
}

/** The trip, without the dark seconds in which the game loads, and with a soft start and end of the sound. */
export function trailerWords(item: Item, movie: string, to: string): string[] {
  const { rate } = item.video!;
  return [
    ...["-ss", "3", "-i", movie],
    ...["-af", "afade=t=in:d=1,afade=t=out:st=56:d=2,loudnorm=I=-18:TP=-2", "-ar", "48000"],
    ...["-vf", "scale=1280:-2:flags=lanczos", "-pix_fmt", "yuv420p"],
    ...["-c:v", "libx264", "-preset", "slow", "-crf", "23"],
    ...["-maxrate", `${rate}k`, "-bufsize", `${rate * 2}k`],
    ...["-c:a", "aac", "-b:a", "128k", "-map_metadata", "-1", "-movflags", "+faststart", to],
  ];
}
