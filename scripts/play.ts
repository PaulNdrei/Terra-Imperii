// `bun run play`: compiles the C# code and opens the game.
import { join } from "node:path";
import { programPath, toolEnvironment } from "./lib/tools.ts";

const project = join(import.meta.dirname, "..", "src", "Game");
const run = (command: string[]): number =>
  Bun.spawnSync(command, { stdout: "inherit", stderr: "inherit", env: toolEnvironment() }).exitCode;
const built = run([programPath("dotnet"), "build", project, "-v", "quiet"]);
if (built !== 0) process.exit(built);
// Godot plays only imported music and sounds. A fresh copy of the repository has none.
const godot = programPath("godot");
Bun.spawnSync([godot, "--headless", "--path", project, "--import"], { env: toolEnvironment() });
process.exit(run([godot, "--path", project, ...process.argv.slice(2)]));
