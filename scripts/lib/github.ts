// The REST part of the API of GitHub. A cloud session has no other part, so `gh pr` and `gh issue` fail there.
const repository = "guplem/Terra-Imperii";

/** The answer, or undefined when the thing does not exist. */
export function github(path: string, method = "GET", data?: unknown): any {
  const result = Bun.spawnSync(
    [
      "gh",
      "api",
      "-X",
      method,
      `repos/${repository}/${path}`,
      ...(data === undefined ? [] : ["--input", "-"]),
    ],
    { stdin: data === undefined ? "ignore" : Buffer.from(JSON.stringify(data)) },
  );
  const text = result.stdout.toString();
  if (result.exitCode !== 0) {
    if (text.includes('"404"')) return undefined;
    throw new Error(`GitHub refused ${method} ${path}: ${text} ${result.stderr.toString()}`);
  }
  return text.trim() === "" ? undefined : JSON.parse(text);
}
