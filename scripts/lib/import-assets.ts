import { join } from "node:path";
import { programPath, toolEnvironment } from "./tools.ts";

const project = join(import.meta.dirname, "..", "..", "src", "Game");

function runGodot(): number | null {
  const command = [programPath("godot"), "--headless", "--path", project, "--import"];
  // Its progress goes to the error output, so a script can print only its result.
  return Bun.spawnSync(command, { stdout: 2, stderr: "inherit", env: toolEnvironment() }).exitCode;
}

// Godot converts the pictures, models and sounds to its own format. It can crash while it closes,
// after good work. The second run keeps that work, so a real error fails two times.
export function importAssets(run: () => number | null = runGodot): void {
  const first = run();
  if (first === 0) return;
  console.warn(`WARNING: the import of Godot ended with code ${first}. It runs again.`);
  const second = run();
  if (second !== 0) throw new Error(`The import of Godot failed two times, with code ${second}.`);
}
