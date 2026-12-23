// `bun run play`: compiles the C# code and opens the game.
import { join } from "node:path";
import { programPath, toolEnvironment } from "./lib/tools.ts";

const project = join(import.meta.dirname, "..", "src", "Game");
const run = (command: string[]): number =>
  Bun.spawnSync(command, { stdout: "inherit", stderr: "inherit", env: toolEnvironment() }).exitCode;
const built = run([programPath("dotnet"), "build", project, "-v", "quiet"]);
process.exit(built || run([programPath("godot"), "--path", project, ...process.argv.slice(2)]));
