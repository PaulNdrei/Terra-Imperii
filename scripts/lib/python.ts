// The music is made with Python and numpy. They are not in tools.json, because only the person or the
// agent that changes the music needs them.
const candidates = ["python3", "python"];

/** The first Python that has numpy, or undefined. Windows has a false `python3` that only opens a shop. */
export function pythonWithNumpy(
  works: (program: string) => boolean = (program) => {
    if (Bun.which(program) === null) return false;
    return (
      Bun.spawnSync([program, "-c", "import numpy"], { stdout: "ignore", stderr: "ignore" }).exitCode === 0
    );
  },
): string | undefined {
  return candidates.find(works);
}
