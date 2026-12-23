// `bun run play-test [name]`: a robot plays the game with real mouse and key events. Each file in `test/play` is one
// game. It needs a screen, so it is not a part of `bun run check`.
import { readdirSync, readFileSync } from "node:fs";
import { basename, join } from "node:path";
import { importAssets } from "./lib/import-assets.ts";
import { outOfSight, programPath, toolEnvironment } from "./lib/tools.ts";

const root = join(import.meta.dirname, "..");
const folder = join(root, "test", "play");
const project = join(root, "src", "Game");
const wanted = process.argv[2];
const env = toolEnvironment();
const built = Bun.spawnSync([programPath("dotnet"), "build", project, "-v", "quiet"], {
  stdout: "inherit",
  env,
});
if (built.exitCode !== 0) process.exit(1);
importAssets();
const godot = outOfSight(programPath("godot"));
let failed = false;
for (const file of readdirSync(folder)) {
  const name = basename(file, ".txt");
  if (wanted !== undefined && wanted !== name) continue;
  const options = ["--audio-driver", "Dummy"];
  // A script can need options of the game: `# options: --save-every=600`.
  const own =
    /^# options: (.+)$/m
      .exec(readFileSync(join(folder, file), "utf8"))?.[1]
      ?.trim()
      .split(" ") ?? [];
  const game = Bun.spawnSync(
<<<<<<< HEAD
    [programPath("godot"), ...options, "--path", project, "--", `--robot=${join(folder, file)}`, ...own],
=======
    [...godot, ...options, "--path", project, "--", `--robot=${join(folder, file)}`],
>>>>>>> origin/main
    { env, timeout: 300_000 },
  );
  const output = game.stdout.toString() + game.stderr.toString();
  const ok =
    game.exitCode === 0 && output.includes("ROBOT done") && !/^(SCRIPT )?ERROR: System/m.test(output);
  console.log(`${ok ? "ok  " : "FAIL"} ${name}`);
  if (!ok) console.log(output);
  failed ||= !ok;
}
process.exit(failed ? 1 : 0);
