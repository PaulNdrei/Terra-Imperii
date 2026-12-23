// The videos of the web page are too heavy for the history of git, so they are files of one fixed GitHub release.
// `site/media.json` holds the checksum of each video, and the checksum is a part of its name there. So each commit always
// gets its own videos, and a new video never replaces an old one.
//
// The release is a pre-release with a tag that is not a version. The game, the installer and the release workflow read
// only "the latest release" and the tags `v*`, so they never see it.
import { createHash } from "node:crypto";
import { existsSync, readFileSync, writeFileSync } from "node:fs";
import { join } from "node:path";

export const mediaRelease = "web-media";
const inRepository = ["--repo", "guplem/Terra-Imperii"];
const releaseFiles = `https://github.com/guplem/Terra-Imperii/releases/download/${mediaRelease}`;

export type Checksums = Record<string, string>;

export const checksum = (bytes: Uint8Array): string => createHash("sha256").update(bytes).digest("hex");

export const assetName = (file: string, sum: string): string => `${sum.slice(0, 16)}-${file}`;

export function readChecksums(site: string): Checksums {
  return JSON.parse(readFileSync(join(site, "media.json"), "utf8")) as Checksums;
}

export function writeChecksums(site: string, sums: Checksums): void {
  const sorted = Object.fromEntries(Object.entries(sums).sort(([a], [b]) => a.localeCompare(b)));
  writeFileSync(join(site, "media.json"), `${JSON.stringify(sorted, null, 2)}\n`);
}

export const isInPlace = (path: string, sum: string): boolean =>
  existsSync(path) && checksum(readFileSync(path)) === sum;

async function fromRelease(name: string): Promise<Uint8Array> {
  const answer = await fetch(`${releaseFiles}/${name}`);
  if (!answer.ok) throw new Error(`The release ${mediaRelease} has no file ${name} (${answer.status}).`);
  return new Uint8Array(await answer.arrayBuffer());
}

/** Puts each video of this commit into `site/media`. A wrong file is an error, and nothing is written. */
export async function downloadMedia(site: string, download = fromRelease): Promise<string[]> {
  const written: string[] = [];
  for (const [file, sum] of Object.entries(readChecksums(site))) {
    const path = join(site, "media", file);
    if (isInPlace(path, sum)) continue;
    const bytes = await download(assetName(file, sum));
    if (checksum(bytes) !== sum) throw new Error(`The checksum of ${file} is wrong.`);
    writeFileSync(path, bytes);
    written.push(file);
  }
  return written;
}

function gh(...words: string[]): string {
  const result = Bun.spawnSync(["gh", ...words], { stdin: "ignore" });
  if (result.exitCode !== 0) throw new Error(`gh failed: ${result.stderr.toString()}`);
  return result.stdout.toString().trim();
}

/** Puts the videos of this copy into the release. It never deletes one, because an older commit can need it. */
export function uploadMedia(site: string): string[] {
  const uploaded: string[] = [];
  const exists =
    Bun.spawnSync(["gh", "release", "view", mediaRelease, ...inRepository], { stdin: "ignore" }).exitCode ===
    0;
  if (!exists) {
    // Not the latest one and only a pre-release: the game and the installer ask GitHub for the latest release.
    const about = "The videos of the web page. The game is not here: take the latest release.";
    gh(
      "release",
      "create",
      mediaRelease,
      ...inRepository,
      "--prerelease",
      "--latest=false",
      "--title",
      "Videos of the web page",
      "--notes",
      about,
    );
  }
  const there = gh(
    "release",
    "view",
    mediaRelease,
    ...inRepository,
    "--json",
    "assets",
    "--jq",
    ".assets[].name",
  ).split(/\r?\n/);
  for (const [file, sum] of Object.entries(readChecksums(site))) {
    const path = join(site, "media", file);
    const name = assetName(file, sum);
    if (there.includes(name)) continue;
    if (!isInPlace(path, sum)) throw new Error(`${file} is not the video of site/media.json.`);
    // `gh release upload` would keep the name of the file, without its checksum.
    const to = gh(
      "api",
      `repos/guplem/Terra-Imperii/releases/tags/${mediaRelease}`,
      "--jq",
      ".upload_url",
    ).replace(/\{.*$/, "");
    gh(
      "api",
      "--method",
      "POST",
      "-H",
      "Content-Type: video/mp4",
      `${to}?name=${name}`,
      "--input",
      path,
      "--jq",
      ".name",
    );
    uploaded.push(file);
  }
  return uploaded;
}
