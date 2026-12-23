import { resolve } from "node:path";

/** The options for the game. Godot starts in its own folder, so the path of a save must be whole. */
export function gameOptions(words: readonly string[]): string[] {
  const save = "--save=";
  return words
    .filter((word) => word.startsWith("--"))
    .map((word) => (word.startsWith(save) ? save + resolve(word.slice(save.length)) : word));
}
