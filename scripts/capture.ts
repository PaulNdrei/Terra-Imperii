// `bun run capture [file.png]`: saves a picture of the game and checks the cost of the scene.
// A cloud machine has no graphics card: run it as `xvfb-run bun run capture`.
import { mkdirSync } from "node:fs";
import { dirname, join, resolve } from "node:path";
import { programPath, toolEnvironment } from "./lib/tools.ts";

const limits = { triangles: 1_500_000, drawCalls: 1500 };
const project = join(import.meta.dirname, "..", "src", "Game");
const file = resolve(process.argv[2] ?? join(import.meta.dirname, "..", "captures", "game.png"));
mkdirSync(dirname(file), { recursive: true });

const env = toolEnvironment();
const build = Bun.spawnSync([programPath("dotnet"), "build", project, "-v", "quiet"], {
  stdout: "inherit",
  env,
});
if (build.exitCode !== 0) process.exit(1);
const godot = programPath("godot");
Bun.spawnSync([godot, "--headless", "--path", project, "--import"], { env });
const game = Bun.spawnSync([godot, "--audio-driver", "Dummy", "--path", project, "--", `--capture=${file}`], {
  env,
  timeout: 120_000,
});
const output = game.stdout.toString() + game.stderr.toString();
const cost = /CAPTURE triangles=(\d+) drawCalls=(\d+)/.exec(output);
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
