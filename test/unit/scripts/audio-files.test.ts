import { expect, test } from "bun:test";
import { existsSync, readFileSync, readdirSync } from "node:fs";
import { join } from "node:path";

const audio = join(import.meta.dirname, "..", "..", "..", "src", "Game", "Audio");
const code = (name: string): string => readFileSync(join(audio, name), "utf8");
const sounds = [...code("Sound.cs").matchAll(/ = new\("([a-z-]+)"/g)].map((match) => match[1]!);
// Each people names its horn, and a horn has two sounds.
const peoples = join(audio, "..", "..", "Play", "Civilizations");
const horns = readdirSync(peoples)
  .filter((file) => file.endsWith(".cs"))
  .flatMap((file) => [...readFileSync(join(peoples, file), "utf8").matchAll(/\bHorn = "([a-z-]+)"/g)])
  .flatMap((match) => [`${match[1]}-good-news`, `${match[1]}-warning`]);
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
  expect(horns.length).toBeGreaterThan(0);
  expect([...owners].sort()).toEqual([...new Set([...sounds, ...horns])].sort());
  expect(files.filter((file) => !existsSync(join(audio, "Sounds", `${file}.import`)))).toEqual([]);
});

// The loudness of each recipe, in decibels over the reference of `art/music/synth/dsp.py`.
const recipes = readFileSync(join(audio, "..", "..", "..", "art", "music", "recipes.py"), "utf8");
const loudness = new Map(
  [...recipes.matchAll(/(?:single|placed|loop)\("([a-z-]+)",(.*)\),/g)].map((match) => {
    const numbers = match[2]!.replace(/lambda.*?\)/, "").match(/-?[\d.]+/g)!;
    const isLoop = match[0].startsWith("loop");
    return [match[1]!, Number(isLoop ? numbers.at(-1) : numbers.at(-2)) - 20];
  }),
);
const heard = [...code("Sound.cs").matchAll(/ = new\("([a-z-]+)"(.*)\);/g)]
  .filter((match) => loudness.has(match[1]!))
  .map((match) => ({
    name: match[1]!,
    reach: Number(/(?:Reach: |AudioBuses\.Nature, )(\d+)/.exec(match[2]!)?.[1] ?? 160),
    level: loudness.get(match[1]!)!,
    isLoop: match[2]!.includes("Loop: true"),
  }));

// The rule of Godot for a sound at a place: half as loud at each double distance, and nothing at the end of its reach.
const levelAt = ({ reach, level }: { reach: number; level: number }, far: number): number =>
  far >= reach ? -Infinity : level + 20 * Math.log10((reach / 8 / far) * (1 - far / reach));

test("a full town from far stays below the music", () => {
  // A finished piece has -18 LUFS, and its channel takes 4 dB away.
  const quietMusic = -22;
  const most = Number(/ Most = (\d+)/.exec(code("../../Play/Hearing/Voices.cs"))![1]);
  // A tree or a wall that falls is an event, and not a part of the carpet.
  const carpet = heard.filter(({ name }) => !name.startsWith("falling-"));
  // A line that the patterns do not read would vanish from this test.
  expect(loudness.size).toBe(recipes.match(/^ {4}(single|placed|loop)\(/gm)!.length);
  expect(heard.length).toBe(loudness.size);
  for (const far of [90, 130, 200]) {
    const levels = carpet.map((sound) => levelAt(sound, far));
    const loops = carpet.flatMap(({ isLoop }, i) => (isLoop ? [levels[i]!] : []));
    const loudestWork = Math.max(...levels.filter((_, i) => !carpet[i]!.isLoop));
    // The worst case: each place that is left has the loudest sound, and all of them hit in one moment.
    const all = [...loops, ...Array<number>(most - loops.length).fill(loudestWork)];
    const total = 10 * Math.log10(all.reduce((sum, level) => sum + 10 ** (level / 10), 0));
    expect(total).toBeLessThan(quietMusic);
  }
});
