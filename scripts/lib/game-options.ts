import { resolve } from "node:path";

const save = "--save=";

/** The words for the game. Godot starts in its own folder, so the path of a save must be whole. */
export function gameOptions(words: readonly string[]): string[] {
  return words.map((word) => (word.startsWith(save) ? save + resolve(word.slice(save.length)) : word));
}

/** The town of a motion check when the person gives no city. */
export function motionScene(options: readonly string[]): string[] {
  const town = options.some((option) => option.startsWith(save)) ? [] : ["--scene=town", "--citizens=40"];
  return [...town, "--time=15", "--season=0.1"];
}
