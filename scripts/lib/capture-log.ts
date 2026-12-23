// Reads what the game prints, so a slow or broken picture shows its reason in the log of the job.

export const hasError = (output: string): boolean => /^(SCRIPT )?ERROR/m.test(output);

/** The message of Godot about things that stayed in the memory, or an empty text. */
export const leaksOf = (output: string): string => /^WARNING: .*leaked at exit.*$/m.exec(output)?.[0] ?? "";

const text = (name: string, seconds: number): string => `${name} ${seconds.toFixed(1)}`;

/** One line with the seconds of each step. The game prints `START part=seconds ...` and `PICTURE seconds=...`. */
export function secondsText(
  steps: Readonly<Record<string, number>>,
  output: string,
  gameSeconds: number,
): string {
  const done = Object.entries(steps).map(([name, seconds]) => text(name, seconds));
  const line = /^START (.+)$/m.exec(output)?.[1];
  if (line === undefined) return `Seconds: ${[...done, text("game", gameSeconds)].join(", ")}.`;
  const parts = [...line.matchAll(/(\S+)=([\d.]+)/g)].map((part) => [part[1]!, Number(part[2])] as const);
  const start = parts.reduce((sum, part) => sum + part[1], 0);
  done.push(`${text("start", start)} (${parts.map((part) => text(...part)).join(", ")})`);
  const picture = /^PICTURE seconds=([\d.]+)/m.exec(output)?.[1];
  if (picture !== undefined) {
    done.push(text("picture", Number(picture) - start), text("close", gameSeconds - Number(picture)));
  }
  return `Seconds: ${done.join(", ")}.`;
}
