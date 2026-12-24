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

/**
 * The words after the program of Godot. The time between two pictures is fixed, so a slow computer plays the same game as
 * a fast one. Two programs that play together (`isShared`) need the real time for the network.
 */
export function robotArguments(game: {
  project: string;
  script: string;
  options: string[];
  isShared: boolean;
}): string[] {
  const { project, script, options, isShared } = game;
  return [
    ...["--audio-driver", "Dummy", ...(isShared ? [] : ["--fixed-fps", "30", "--disable-vsync"])],
    ...["--path", project, "--", `--robot=${script}`, ...options, ...(isShared ? [] : ["--steady=1"])],
  ];
}

/** Godot can end with code 0 after an error, so the output counts too. */
export function playedWell(code: number, output: string): boolean {
  return code === 0 && output.includes("ROBOT done") && !/^(SCRIPT )?ERROR: System/m.test(output);
}
