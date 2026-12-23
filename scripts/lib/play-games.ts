export interface PlayTest {
  /** The steps of each start of the game. */
  games: string[];
  /** The options of the game, such as `--save-every=600`. */
  options: string[];
}

/** Reads a script of `test/play`. A line `restart` closes the game and starts it again with the same settings. */
export function playTestOf(text: string): PlayTest {
  return {
    games: text.split(/^restart\s*$/m),
    options: /^# options: (.+)$/m.exec(text)?.[1]?.trim().split(" ") ?? [],
  };
}
