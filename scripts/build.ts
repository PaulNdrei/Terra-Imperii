// `bun run build [--version X.Y.Z] [--only game|launcher]`: exports the game for this system and puts three files in `dist`:
// the zip of the game, the launcher, and the license notices of both. An export for the other system runs on that system.
import { mkdirSync, readFileSync, rmSync, writeFileSync, copyFileSync, existsSync } from "node:fs";
import { join } from "node:path";
import { parseArgs } from "node:util";
import {
  assetName,
  gameProgram,
  hostPlatform,
  launcherAsset,
  launcherProgram,
  licensesAsset,
  withVersion,
} from "./lib/build-plan.ts";
import { importAssets } from "./lib/import-assets.ts";
import { licensesFile, licensesText, noticesOf } from "./lib/licenses.ts";
import { giveWay, programPath, toolEnvironment } from "./lib/tools.ts";

giveWay();

const { values } = parseArgs({
  options: { version: { type: "string", default: "0.0.0" }, only: { type: "string" } },
});
const root = join(import.meta.dirname, "..");
const dist = join(root, "dist");
const game = join(dist, "game");

const env = toolEnvironment();
if (hostPlatform === "windows") {
  // The native compiler finds Visual Studio with vswhere, which is not in PATH.
  const name = Object.keys(env).find((key) => key.toUpperCase() === "PATH")!;
  env[name] = `${env[name]};${process.env["ProgramFiles(x86)"]}\\Microsoft Visual Studio\\Installer`;
}

function run(command: readonly string[], cwd = root): void {
  const result = Bun.spawnSync([...command], { cwd, stdout: "inherit", stderr: "inherit", env });
  if (result.exitCode !== 0) throw new Error(`${command.join(" ")} failed with code ${result.exitCode}.`);
}

function exportGame(): void {
  const godot = programPath("godot");
  const project = join(root, "src", "Game");
  const settings = join(project, "project.godot");
  const original = readFileSync(settings, "utf8");
  writeFileSync(settings, withVersion(original, values.version));
  try {
    importAssets();
    run([
      godot,
      "--headless",
      "--path",
      project,
      "--export-release",
      hostPlatform,
      join(game, gameProgram(hostPlatform)),
    ]);
  } finally {
    writeFileSync(settings, original);
  }
  // Godot can end with code 0 after a failed C# build. The files show the truth.
  const code = join(game, `data_Terra.Game_${hostPlatform === "linux" ? "linuxbsd" : hostPlatform}_x86_64`);
  for (const file of [join(game, gameProgram(hostPlatform)), join(code, "Terra.Game.dll")]) {
    if (!existsSync(file)) throw new Error(`Godot did not export ${file}.`);
  }
  writeFileSync(join(game, licensesFile), licensesText(noticesOf(root, join(code, "Terra.Game.deps.json"))));
}

function zipGame(): void {
  const target = join(dist, assetName(hostPlatform));
  if (hostPlatform === "windows")
    run([`${process.env["SystemRoot"]}\\System32\\tar.exe`, "-a", "-cf", target, "*"], game);
  else run(["zip", "-qr", target, "."], game);
}

function publishLauncher(): void {
  const out = join(dist, "launcher");
  const runtime = hostPlatform === "windows" ? "win-x64" : "linux-x64";
  run([programPath("dotnet"), "publish", "src/Launcher", "-c", "Release", "-r", runtime, "-o", out]);
  copyFileSync(join(out, launcherProgram(hostPlatform)), join(dist, launcherAsset(hostPlatform)));
}

mkdirSync(dist, { recursive: true });
if (values.only !== "launcher") {
  rmSync(game, { recursive: true, force: true });
  mkdirSync(game);
  exportGame();
  rmSync(join(dist, assetName(hostPlatform)), { force: true });
  zipGame();
  copyFileSync(join(game, licensesFile), join(dist, licensesAsset(hostPlatform)));
}
if (values.only !== "game") publishLauncher();
console.log(`Built ${values.version} for ${hostPlatform} in ${dist}.`);
