// `bun run save-progress <file> <description>`: copies a picture, a video or a song to the progress
// folder of the person, so they can see how the game grows. The file ~/.terra-imperii/progress-folder
// holds the path of the folder. A computer without that file, such as a cloud machine, saves nothing.
import { copyFileSync, existsSync, mkdirSync, readFileSync } from "node:fs";
import { homedir } from "node:os";
import { join } from "node:path";
import { progressName } from "./lib/progress.ts";

const [file, ...words] = process.argv.slice(2);
if (file === undefined || words.length === 0) {
  console.error("Usage: bun run save-progress <file> <description>");
  process.exit(2);
}
const setting = join(homedir(), ".terra-imperii", "progress-folder");
if (!existsSync(setting)) {
  console.log("This computer has no progress folder. Nothing saved.");
  process.exit(0);
}
const folder = readFileSync(setting, "utf8").trim();
mkdirSync(folder, { recursive: true });
const target = join(folder, progressName(file, words.join(" "), new Date()));
copyFileSync(file, target);
console.log(`Saved ${target}`);
