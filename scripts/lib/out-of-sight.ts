// Builds the runner that hides the windows, with the C# compiler that each Windows has.
import { copyFileSync, existsSync, mkdirSync, readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { outOfSightRunner } from "./tools.ts";

const source = join(import.meta.dirname, "..", "out-of-sight", "OutOfSight.cs");

export function buildOutOfSight(home: string): void {
  const runner = outOfSightRunner(home);
  const builtFrom = join(dirname(runner), "built-from.cs");
  // Windows cannot replace a program that runs, so build it only when its source changed.
  if (existsSync(runner) && existsSync(builtFrom) && readFileSync(builtFrom).equals(readFileSync(source))) {
    return;
  }
  mkdirSync(dirname(runner), { recursive: true });
  const compiler = `${process.env["SystemRoot"]}\\Microsoft.NET\\Framework64\\v4.0.30319\\csc.exe`;
  const result = Bun.spawnSync([compiler, "/nologo", "/optimize", `/out:${runner}`, source], {
    stdout: "inherit",
    stderr: "inherit",
  });
  if (result.exitCode !== 0) throw new Error(`The build of ${runner} failed.`);
  copyFileSync(source, builtFrom);
  console.log(`out-of-sight: built ${runner}`);
}
