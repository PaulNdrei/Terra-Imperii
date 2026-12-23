// `bun run maps [name ...]`: builds the maps of the real Earth from the recipes in `art/maps/recipes`, or only the
// named ones. The first time, it downloads the sources. docs/setup.md says what it needs.
import { join } from "node:path";
import { pythonWithNumpy } from "./lib/python.ts";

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
process.exit(result.exitCode);
