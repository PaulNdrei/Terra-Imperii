// Looks at pictures and videos with ffmpeg: is one empty, and did it change for the eye?

const lookWidth = 320;
const lookHeight = 180;
export const momentsOfVideo = 5;

/** The spread of the light, from 0 (one flat color) to about 100. */
export function contrast(gray: Uint8Array): number {
  if (gray.length === 0) return 0;
  const middle = gray.reduce((sum, value) => sum + value, 0) / gray.length;
  return Math.sqrt(gray.reduce((sum, value) => sum + (value - middle) ** 2, 0) / gray.length);
}

/** The share of the points that changed so much that an eye sees it. 0 is equal, 1 is another picture. */
export function change(before: Uint8Array, after: Uint8Array, visible = 10): number {
  if (before.length !== after.length || before.length === 0) return 1;
  let count = 0;
  for (let i = 0; i < before.length; i++) {
    if (Math.abs(before[i]! - after[i]!) > visible) count++;
  }
  return count / before.length;
}

export function ffmpeg(args: readonly string[]): Uint8Array {
  const result = Bun.spawnSync(["ffmpeg", "-y", "-v", "error", ...args], { stdin: "ignore" });
  if (result.exitCode !== 0) throw new Error(`ffmpeg failed: ${result.stderr.toString()}`);
  return result.stdout;
}

export function secondsOf(file: string): number {
  const words = ["-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", file];
  return Number(Bun.spawnSync(["ffprobe", ...words]).stdout.toString());
}

/** Some moments of a video in a row, or the picture itself. */
export function strip(file: string, width: number): string {
  const size = `scale=${width}:${(width * 9) / 16}:force_original_aspect_ratio=increase,crop=${width}:${(width * 9) / 16}`;
  return file.endsWith(".mp4") ? `fps=${momentsOfVideo / secondsOf(file)},${size}` : size;
}

/** Small gray copies of what a person sees. */
export function look(file: string): Uint8Array {
  const filter = `${strip(file, lookWidth)},format=gray`;
  const bytes = ffmpeg(["-i", file, "-vf", filter, "-f", "rawvideo", "-"]);
  if (bytes.length < lookWidth * lookHeight) throw new Error(`${file} has no picture.`);
  return bytes;
}
