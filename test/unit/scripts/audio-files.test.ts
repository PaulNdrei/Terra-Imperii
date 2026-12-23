import { expect, test } from "bun:test";
import { existsSync, readFileSync, readdirSync } from "node:fs";
import { join } from "node:path";

const audio = join(import.meta.dirname, "..", "..", "..", "src", "Game", "Audio");
const code = (name: string): string => readFileSync(join(audio, name), "utf8");
const sounds = [...code("Sound.cs").matchAll(/ = new\("([a-z-]+)"/g)].map((match) => match[1]!);
const music = [...code("MusicLibrary.cs").matchAll(/\["([a-z-]+)"\] = \[([^\]]+)\]/g)].flatMap((match) =>
  [...match[2]!.matchAll(/"([a-z-]+)"/g)].map((piece) => `Music/${match[1]}/${piece[1]}.ogg`),
);

test("each piece of the music library has a file that Godot can import", () => {
  expect(music.length).toBeGreaterThanOrEqual(4);
  const missing = music
    .flatMap((file) => [file, `${file}.import`])
    .filter((f) => !existsSync(join(audio, f)));
  expect(missing).toEqual([]);
});

test("each sound of the game has a file, and each file belongs to a sound", () => {
  // The code names every sound on its own line. A pattern that finds fewer would hide a missing file.
  expect(sounds.length).toBe(code("Sound.cs").match(/static readonly Sound /g)!.length);
  const files = readdirSync(join(audio, "Sounds")).filter((file) => file.endsWith(".ogg"));
  const owners = new Set(files.map((file) => file.replace(/(-\d+)?\.ogg$/, "")));
  expect([...owners].sort()).toEqual([...sounds].sort());
  expect(files.filter((file) => !existsSync(join(audio, "Sounds", `${file}.import`)))).toEqual([]);
});
