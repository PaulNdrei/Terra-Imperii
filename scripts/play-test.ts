// `bun run play-test [name]`: a robot plays the game with real mouse and key events. Each file in `test/play` is one
// game. It needs a screen, so it is not a part of `bun run check`.
import { mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { basename, join } from "node:path";
import { importAssets } from "./lib/import-assets.ts";
import { playTestOf } from "./lib/play-games.ts";
import { giveWay, outOfSight, programPath, toolEnvironment } from "./lib/tools.ts";

giveWay();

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
  // A script can need options of the game: `# options: --save-every=600`. A line `restart` starts the game again.
  const { games, options } = playTestOf(readFileSync(join(folder, file), "utf8"));
  const temporary = mkdtempSync(join(tmpdir(), "terra-play-"));

  // Only a game that starts again needs to keep a choice. It never touches the settings of the person.
  if (games.length > 1) options.push(`--settings=${join(temporary, "settings.cfg")}`);
  let output = "";
  let ok = true;
  for (const [number, steps] of games.entries()) {
    const script = join(temporary, `${name}-${number}.txt`);
    writeFileSync(script, steps);
    const game = Bun.spawnSync(
      [...godot, "--audio-driver", "Dummy", "--path", project, "--", `--robot=${script}`, ...options],
      { env, timeout: 300_000 },
    );
    const said = game.stdout.toString() + game.stderr.toString();
    output += said;
    ok = game.exitCode === 0 && said.includes("ROBOT done") && !/^(SCRIPT )?ERROR: System/m.test(said);
    if (!ok) break;
  }
  rmSync(temporary, { recursive: true });
  console.log(`${ok ? "ok  " : "FAIL"} ${name}`);
  if (!ok) console.log(output);
  failed ||= !ok;
}
process.exit(failed ? 1 : 0);
