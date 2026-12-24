import { statSync } from "node:fs";
import { resolve } from "node:path";

const save = "--save=";

/**
 * The words for the game. Godot starts in its own folder, so the path of a save must be whole. Without the file, the
 * game would open nothing and wait until its time is over.
 */
export function gameOptions(words: readonly string[]): string[] {
  return words.map((word) => {
    if (!word.startsWith(save)) return word;
    const file = resolve(word.slice(save.length));
    if (statSync(file, { throwIfNoEntry: false })?.isFile() !== true)
      throw new Error(`There is no save ${file}.`);
    return save + file;
  });
}

/** The town of a motion check when the person gives no city. */
export function motionScene(options: readonly string[]): string[] {
  const town = options.some((option) => option.startsWith(save)) ? [] : ["--scene=town", "--citizens=40"];
  return [...town, "--time=15", "--season=0.1"];
}
