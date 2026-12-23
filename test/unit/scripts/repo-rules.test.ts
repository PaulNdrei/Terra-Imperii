import { expect, test } from "bun:test";
import { posix } from "node:path";
import { repoProblems } from "../../../scripts/lib/repo-rules.ts";

const problems = (files: Record<string, string>): string[] =>
  repoProblems(Object.keys(files), (file) => files[file]!, posix.dirname);

test("a good repository has no problems", () => {
  expect(problems({ "AGENTS.md": "x", "CLAUDE.md": "@AGENTS.md\n", "src/a.cs": "x" })).toEqual([]);
});

test("an AGENTS.md without its CLAUDE.md is a problem, in each folder", () => {
  expect(problems({ "src/Sim/AGENTS.md": "x" })).toEqual([expect.stringContaining("src/Sim/CLAUDE.md")]);
});

test("a CLAUDE.md holds only the pointer", () => {
  expect(problems({ "AGENTS.md": "x", "CLAUDE.md": "@AGENTS.md\nmore" })).toHaveLength(1);
});

test("a long code file is a problem, but long data is not", () => {
  const long = "x\n".repeat(401);
  expect(problems({ "src/a.cs": long, "src/a.json": long })).toEqual([expect.stringContaining("src/a.cs")]);
});

test("a reference picture is never in the public repository", () => {
  expect(problems({ "references/a.jpg": "" })).toHaveLength(1);
});
