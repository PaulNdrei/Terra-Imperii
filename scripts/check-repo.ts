// Checks the files of the repository: size, one CLAUDE.md beside each AGENTS.md, no reference pictures.
import { existsSync, readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { repoProblems } from "./lib/repo-rules.ts";

const root = join(import.meta.dirname, "..");
const listed = Bun.spawnSync(["git", "ls-files", "--cached", "--others", "--exclude-standard"], {
  cwd: root,
});
const files = listed.stdout
  .toString()
  .split("\n")
  .filter((file) => file !== "" && existsSync(join(root, file)));
const problems = repoProblems(files, (file) => readFileSync(join(root, file), "utf8"), dirname);
for (const problem of problems) console.error(problem);
process.exit(problems.length === 0 ? 0 : 1);
