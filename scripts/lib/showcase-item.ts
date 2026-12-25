// What one entry of the list of the showcase holds, and the settings that many entries share.

export interface Item {
  readonly name: string;
  readonly kind: "picture" | "loop" | "trailer";
  /** The options of the game: the scene, the hour and the season. AGENTS.md explains them. */
  readonly options: readonly string[];
  /** What the robot does: it goes to the view and waits for the right moment. */
  readonly steps: readonly string[];
  /** A second program plays in the same city. These are its options and its steps. */
  readonly guest?: { readonly options: readonly string[]; readonly steps: readonly string[] };
  /** The width of the picture, or of the first picture of a video. */
  readonly width: number;
  /** The quality of a picture, from 0 to 100. */
  readonly quality: number;
  /** The largest weight of a picture, in kilobytes. */
  readonly mostKilobytes: number;
  /** For a loop or a trailer. `rate` is in kilobits for each second. */
  readonly video?: { readonly seconds: number; readonly rate: number; readonly mostKilobytes: number };
  /** One file for each language, such as `citizen-en.webp`. Only these show the panels and their words. */
  readonly languages?: readonly string[];
  /** Makes `share.jpg` too, for a link in a chat. */
  readonly isShared?: boolean;
}

export const town = ["--scene=town", "--citizens=100", "--play-for=60"];
export const picture = { kind: "picture", width: 1280, quality: 78, mostKilobytes: 200 } as const;
export const loop = { kind: "loop", width: 1280, quality: 74, mostKilobytes: 200 } as const;
