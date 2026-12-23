// Claude Code finds skills only in `.claude/skills`. This copies them there from `.agents/skills`.
import { cpSync, rmSync } from "node:fs";
import { join } from "node:path";

const root = join(import.meta.dirname, "..");
const target = join(root, ".claude", "skills");
rmSync(target, { recursive: true, force: true });
cpSync(join(root, ".agents", "skills"), target, { recursive: true });
