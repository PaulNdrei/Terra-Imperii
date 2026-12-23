// `bun run models [name...]`: builds the GLB files of the buildings from the scripts in art/buildings.
// To see them: `bun run blender -b -P art/buildings/preview.py -- <name> outside open`.
import { join } from "node:path";
import { allModels, buildScript } from "./lib/model-sets.ts";
import { pickModels } from "./lib/models.ts";
import { programPath } from "./lib/tools.ts";

const folder = join(import.meta.dirname, "..", "art", "buildings");
const names = pickModels(allModels(folder), process.argv.slice(2));
for (const [script, group] of Map.groupBy(names, buildScript)) {
  const result = Bun.spawnSync(
    [programPath("blender"), "-b", "--factory-startup", "-P", join(folder, script), "--", ...group],
    { stdout: "pipe", stderr: "pipe" },
  );
  const output = result.stdout.toString() + result.stderr.toString();
  const built = output.split("\n").filter((line) => line.startsWith("MODEL "));
  console.log(built.join("\n"));
  // Blender ends with code 0 after an error in a script.
  if (result.exitCode !== 0 || built.length !== group.length) {
    console.error(output);
    process.exit(1);
  }
}
