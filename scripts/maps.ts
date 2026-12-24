// `bun run maps [name ...]`: builds the maps of the real Earth from the recipes in `art/maps/recipes`, or only the
// named ones. Then the game paints the pictures of all maps for the page of a new game. The first time, it downloads
// the sources. docs/setup.md says what it needs. `--pictures` only paints: use it after a change of the drawing.
import { mkdirSync } from "node:fs";
import { join } from "node:path";
import { importAssets } from "./lib/import-assets.ts";
import { pythonWithNumpy } from "./lib/python.ts";
import { giveWay, programPath, toolEnvironment } from "./lib/tools.ts";

giveWay();

if (!process.argv.includes("--pictures")) {
  const python = pythonWithNumpy();
  if (python === undefined) {
    console.error("The maps need Python with numpy. See docs/setup.md.");
    process.exit(1);
  }
  const script = join(import.meta.dirname, "..", "art", "maps", "build.py");
  const result = Bun.spawnSync([python, "-B", script, ...process.argv.slice(2)], {
    stdout: "inherit",
    stderr: "inherit",
  });
  if (result.exitCode !== 0) process.exit(result.exitCode);
}

// The game holds the maps, so it needs a build before it can paint them.
const project = join(import.meta.dirname, "..", "src", "Game");
const pictures = join(import.meta.dirname, "..", "src", "Play", "Maps", "Pictures");
mkdirSync(pictures, { recursive: true });
const env = toolEnvironment();
const build = Bun.spawnSync([programPath("dotnet"), "build", project, "-v", "quiet"], {
  stdout: "inherit",
  env,
});
if (build.exitCode !== 0) process.exit(1);
importAssets();
const game = Bun.spawnSync(
  [programPath("godot"), "--headless", "--path", project, "--", `--paint-maps=${pictures}`],
  { env, timeout: 600_000 },
);
const output = game.stdout.toString() + game.stderr.toString();
if (game.exitCode !== 0 || !output.includes("MAPS painted")) {
  console.error(output);
  process.exit(1);
}
console.log(`The pictures of the maps are in ${pictures}.`);
