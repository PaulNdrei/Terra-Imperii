// `bun run motion [trip...] [options]`: travels with the camera and finds things that flicker or jump.
// It writes the worst places as strips of ten pictures to `captures/motion/<trip>/`. Open only these strips.
// It needs a graphics card and about one minute for each trip, so `bun run check` leaves it out.
import { mkdirSync, rmSync } from "node:fs";
import { join } from "node:path";
import { gameOptions, motionScene } from "./lib/game-options.ts";
import { importAssets } from "./lib/import-assets.ts";
import { giveWay, outOfSight, programPath, toolEnvironment } from "./lib/tools.ts";

giveWay();

const trips = [
  "wheel-town",
  "wheel-forest",
  "pan-far",
  "pan-middle",
  "pan-near",
  "turn",
  "walk-town",
  "walk-forest",
];
const mostSeconds = 900;
const root = join(import.meta.dirname, "..");
const project = join(root, "src", "Game");
const words = process.argv.slice(2);
const options = gameOptions(words.filter((word) => word.startsWith("--")));
const names = words.filter((word) => !word.startsWith("--"));
const unknown = names.find((name) => !trips.includes(name));
if (unknown !== undefined) {
  console.error(`There is no trip "${unknown}". Choose from: ${trips.join(", ")}.`);
  process.exit(1);
}
const env = toolEnvironment();
const built = Bun.spawnSync([programPath("dotnet"), "build", project, "-v", "quiet"], {
  stdout: "inherit",
  env,
});
if (built.exitCode !== 0) process.exit(1);
importAssets();

const godot = outOfSight(programPath("godot"));

// The first option with a name counts, so the options of the person come before these.
const scene = motionScene(options);
let failed = false;
for (const trip of names.length === 0 ? trips : names) {
  const folder = join(root, "captures", "motion", trip);
  rmSync(folder, { recursive: true, force: true });
  mkdirSync(folder, { recursive: true });
  const started = performance.now();
  const engine = ["--audio-driver", "Dummy", "--fixed-fps", "30", "--disable-vsync", "--path", project];
  const game = Bun.spawnSync(
    [...godot, ...engine, "--", `--motion=${trip}`, `--motion-folder=${folder}`, ...options, ...scene],
    { env, timeout: mostSeconds * 1000 },
  );
  const output = game.stdout.toString() + game.stderr.toString();
  const table = [...output.matchAll(/MOTION (.*?)\r?$/gm)].map((match) => match[1]);
  if (game.exitCode !== 0 || table.length === 0 || /^(SCRIPT )?ERROR/m.test(output)) {
    console.error(`FAIL ${trip}\n${output}`);
    failed = true;
    continue;
  }
  console.log(`${table.join("\n")}\n${folder} (${Math.round((performance.now() - started) / 1000)} s)\n`);
}
process.exit(failed ? 1 : 0);
