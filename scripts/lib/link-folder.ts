import { existsSync, lstatSync, mkdirSync, symlinkSync, unlinkSync } from "node:fs";
import { dirname } from "node:path";

// Makes `target` show the files of `source`. A restored cache can hold a link to nothing:
// `existsSync` follows the link and says no, but the link itself is still in the way.
export function linkFolder(source: string, target: string): void {
  if (existsSync(target)) return;
  mkdirSync(dirname(target), { recursive: true });
  if (lstatSync(target, { throwIfNoEntry: false }) !== undefined) unlinkSync(target);
  symlinkSync(source, target, "junction");
}
