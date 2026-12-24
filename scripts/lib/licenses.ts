// The license notices of all that an installed game contains. The MIT license asks that each copy has them, so the build
// puts them in one text file beside the game.
import { existsSync, mkdtempSync, readFileSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { programPath, toolEnvironment } from "./tools.ts";

/** The page of credits opens this file (`src/Play/Words/Credits.cs`). */
export const licensesFile = "LICENSES.txt";

/** What Godot says about itself and the libraries in it. */
export interface EngineNotices {
  readonly license: string;
  readonly copyright: readonly {
    readonly name: string;
    readonly parts: readonly { readonly copyright: readonly string[]; readonly license: string }[];
  }[];
  readonly licenses: Readonly<Record<string, string>>;
}

export interface Notices {
  readonly game: string;
  readonly engine: EngineNotices;
  readonly runtime: { readonly license: string; readonly notices: string };
}

function title(text: string): string {
  const line = "=".repeat(80);
  return `${line}\n${text}\n${line}`;
}

export function licensesText({ game, engine, runtime }: Notices): string {
  const libraries = engine.copyright.map(({ name, parts }) =>
    [
      name,
      ...parts.flatMap((part) => [
        ...part.copyright.map((owner) => `  Copyright ${owner}`),
        `  License: ${part.license}`,
      ]),
    ].join("\n"),
  );
  return [
    "Terra Imperii contains the work of other people. This file has their notices and licenses.",
    title("Terra Imperii"),
    game,
    title("Godot Engine"),
    engine.license,
    title("Libraries in Godot Engine. The text of each license is below the list"),
    ...libraries,
    ...Object.entries(engine.licenses).flatMap(([name, text]) => [title(`License: ${name}`), text]),
    title(".NET, in the game and in its launcher"),
    runtime.license,
    title("Libraries in .NET"),
    runtime.notices,
  ]
    .map((part) => part.replaceAll("\r\n", "\n").replace(/^\n+|\s+$/g, ""))
    .join("\n\n")
    .concat("\n");
}

/** The folder of the .NET runtime in the store of NuGet, from the `deps.json` of an exported game. */
export function runtimePackageOf(deps: string): string {
  const { libraries } = JSON.parse(deps) as { libraries: Record<string, unknown> };
  const start = "runtimepack.Microsoft.NETCore.App.Runtime.";
  const name = Object.keys(libraries).find((library) => library.startsWith(start));
  if (name === undefined) throw new Error("The exported game names no .NET runtime.");
  return name.slice("runtimepack.".length).toLowerCase();
}

function outputOf(command: readonly string[]): string {
  const result = Bun.spawnSync([...command], { stderr: "inherit", env: toolEnvironment() });
  if (result.exitCode !== 0) throw new Error(`${command.join(" ")} failed with code ${result.exitCode}.`);
  return result.stdout.toString();
}

// The same Godot that exports the game answers, so an update of Godot cannot leave old notices.
function engineNotices(): EngineNotices {
  const folder = mkdtempSync(join(tmpdir(), "terra-licenses-"));
  try {
    const answer = join(folder, "engine.json");
    const script = join(import.meta.dirname, "engine-notices.gd");
    // The empty folder keeps Godot away from the project, so it loads none of it.
    outputOf([programPath("godot"), "--headless", "--path", folder, "--script", script, "--", answer]);
    // Godot can end with code 0 after an error. The file shows the truth.
    if (!existsSync(answer)) throw new Error("Godot did not write its license notices.");
    return JSON.parse(readFileSync(answer, "utf8")) as EngineNotices;
  } finally {
    rmSync(folder, { recursive: true, force: true });
  }
}

/** All notices of the game that Godot exported with this `deps.json`. */
export function noticesOf(root: string, deps: string): Notices {
  const store = outputOf([
    programPath("dotnet"),
    "nuget",
    "locals",
    "global-packages",
    "--list",
    "--force-english-output",
  ]);
  const runtime = join(
    store.replace(/^.*global-packages:/s, "").trim(),
    runtimePackageOf(readFileSync(deps, "utf8")),
  );
  return {
    game: `${readFileSync(join(root, "NOTICE"), "utf8")}\n${readFileSync(join(root, "LICENSE.md"), "utf8")}`,
    engine: engineNotices(),
    runtime: {
      license: readFileSync(join(runtime, "LICENSE.TXT"), "utf8"),
      notices: readFileSync(join(runtime, "THIRD-PARTY-NOTICES.TXT"), "utf8"),
    },
  };
}
