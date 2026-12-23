// `bun scripts/run-tool.ts <dotnet|godot|blender> [arguments]`: runs our own copy of a build tool.
import { existsSync } from "node:fs";
import { outOfSight, parseToolNames, programPath, toolEnvironment } from "./lib/tools.ts";

const [name, ...args] = process.argv.slice(2);
const [tool] = parseToolNames([name ?? ""]);
const program = programPath(tool!);
if (!existsSync(program)) {
  console.error(`${tool} is not installed. Run: bun run setup ${tool}`);
  process.exit(1);
}
const command = tool === "godot" ? outOfSight(program) : [program];
const result = Bun.spawnSync([...command, ...args], {
  stdin: "inherit",
  stdout: "inherit",
  stderr: "inherit",
  env: toolEnvironment(),
});
process.exit(result.exitCode);
