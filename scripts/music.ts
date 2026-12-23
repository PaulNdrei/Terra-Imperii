// `bun run music [name ...]`: builds the music and the sounds from their scores and recipes, or only the
// named ones. `--parts` also shows the loudness of each instrument. docs/setup.md says what it needs.
import { join } from "node:path";
import { pythonWithNumpy } from "./lib/python.ts";

const python = pythonWithNumpy();
if (python === undefined || Bun.which("ffmpeg") === null) {
  console.error("The music needs Python with numpy, and ffmpeg. See docs/setup.md.");
  process.exit(1);
}
const script = join(import.meta.dirname, "..", "art", "music", "build.py");
const result = Bun.spawnSync([python, "-B", script, ...process.argv.slice(2)], {
  stdout: "inherit",
  stderr: "inherit",
});
process.exit(result.exitCode);
