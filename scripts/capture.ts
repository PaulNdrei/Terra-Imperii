// `bun run capture [file.png] [options]`: saves a picture of the game and checks the cost of the scene.
// The options go to the game, such as `--seed=2` or `--view=400,300,95,75,22` (x, z, zoom, turn, tilt).
// A name with `.avi` saves a video of 30 pictures in a second. It needs a game that ends alone: `--robot=` or `--fly=`.
// With `--robot=script.txt`, a robot plays (see src/Game/Play/Robot.cs) and takes its own pictures with `shot`.
// A cloud machine has no graphics card: run it as `xvfb-run bun run capture`.
import { mkdirSync } from "node:fs";
import { dirname, join, resolve } from "node:path";
import { importAssets } from "./lib/import-assets.ts";
import { outOfSight, programPath, toolEnvironment } from "./lib/tools.ts";

// This stops a game that hangs. With no graphics card, a start needs about one minute.
const mostSeconds = 150;
const mostSecondsOfPlay = 600;
const limits = { triangles: 1_500_000, drawCalls: 1500 };
const project = join(import.meta.dirname, "..", "src", "Game");
const words = process.argv.slice(2);
const options = words.filter((word) => word.startsWith("--"));
const names = words.filter((word) => !word.startsWith("--"));
const file = resolve(names[0] ?? join(import.meta.dirname, "..", "captures", "game.png"));
mkdirSync(dirname(file), { recursive: true });

const env = toolEnvironment();
const build = Bun.spawnSync([programPath("dotnet"), "build", project, "-v", "quiet"], {
  stdout: "inherit",
  env,
});
if (build.exitCode !== 0) process.exit(1);
const isVideo = file.endsWith(".avi");
const isRobot = options.some((option) => option.startsWith("--robot="));
const godot = outOfSight(programPath("godot"));
importAssets();
const seconds = isVideo || isRobot ? mostSecondsOfPlay : mostSeconds;
const game = Bun.spawnSync(
  [
    ...godot,
    ...["--audio-driver", "Dummy", "--path", project],
    ...(isVideo ? ["--write-movie", file, "--fixed-fps", "30"] : []),
    "--",
    ...(isVideo || isRobot ? [] : [`--capture=${file}`]),
    ...options,
  ],
  {
    env,
    timeout: seconds * 1000,
  },
);
const output = game.stdout.toString() + game.stderr.toString();
if (game.exitedDueToTimeout) console.error(`The game did not close in ${seconds} seconds.`);
const cost = /CAPTURE triangles=(\d+) drawCalls=(\d+)/.exec(output);
if (isVideo || isRobot) {
  const isDone = game.exitCode === 0 && (!isRobot || output.includes("ROBOT done"));
  if (!isDone || /^(SCRIPT )?ERROR: System/m.test(output)) {
    console.error(output);
    process.exit(1);
  }
  process.exit(0);
}
if (game.exitCode !== 0 || cost === null || /^(SCRIPT )?ERROR/m.test(output)) {
  console.error(output);
  process.exit(1);
}
const [triangles, drawCalls] = [Number(cost[1]), Number(cost[2])];
console.log(`${file}: ${triangles} triangles, ${drawCalls} draw calls.`);
if (triangles > limits.triangles || drawCalls > limits.drawCalls) {
  console.error(`The scene is too heavy. The limits are ${JSON.stringify(limits)}.`);
  process.exit(1);
}
