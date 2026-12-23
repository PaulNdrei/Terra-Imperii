// `bun run pr-picture <pull request> "<caption>" <picture> [--before=<picture>]`: shows a picture in the description of
// a pull request. A short video becomes a moving picture. Call it once for each picture. The same caption replaces it.
//
// GitHub cannot attach a file to a description from a script. So the pictures go to the branch `captures`, which never
// merges, in one folder for each pull request. It uses only the REST part of the API, because a cloud session has no
// other part, and it touches no file or branch of your copy.
import { existsSync, mkdtempSync, readFileSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { galleryOf, withGallery, withPicture, type Picture } from "./lib/pr-pictures.ts";
import { ffmpeg } from "./lib/showcase-look.ts";

const repository = "guplem/Terra-Imperii";
const branch = "captures";
const longestVideo = 6; // seconds

const words = process.argv.slice(2).filter((word) => !word.startsWith("--before="));
const before = process.argv.find((word) => word.startsWith("--before="))?.slice("--before=".length);
const [number, caption, picture] = words;
if (!/^\d+$/.test(number ?? "") || !caption || !picture || words.length !== 3) {
  console.error(
    'Usage: bun run pr-picture <pull request> "<caption>" <picture or video> [--before=<picture>]',
  );
  process.exit(2);
}
for (const file of [picture, before]) {
  if (file !== undefined && !existsSync(file)) {
    console.error(`${file} does not exist.`);
    process.exit(2);
  }
}

function api(path: string, method = "GET", data?: unknown): any {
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
  return JSON.parse(text);
}

const folder = `pr-${number}`;
const temporary = mkdtempSync(join(tmpdir(), "terra-pictures-"));

/** The picture as a small WebP file, in the form that the API wants. */
function small(file: string, name: string): string {
  const target = join(temporary, name);
  const isVideo = /\.(mp4|webm|avi|gif)$/i.test(file);
  const size = isVideo ? "fps=10,scale='min(720,iw)':-2" : "scale='min(1600,iw)':-2";
  const form = isVideo
    ? ["-t", `${longestVideo}`, "-c:v", "libwebp_anim", "-loop", "0", "-quality", "40"]
    : ["-c:v", "libwebp", "-quality", "85"];
  ffmpeg(["-i", file, "-vf", size, "-an", ...form, target]);
  return api("git/blobs", "POST", { content: readFileSync(target).toString("base64"), encoding: "base64" })
    .sha;
}

function publish(): string {
  const tip: string | undefined = api(`git/ref/heads/${branch}`)?.object.sha;
  const list = tip && api(`contents/${folder}/pictures.json?ref=${tip}`);
  const old: Picture[] = list ? JSON.parse(Buffer.from(list.content, "base64").toString()) : [];
  const pictures = withPicture(old, added);
  const text = (path: string, content: string) => ({
    path: `${folder}/${path}`,
    mode: "100644",
    type: "blob",
    content,
  });
  const replaced = old.filter((item) => item.caption === caption);
  const gone = replaced.flatMap((item) => [item.now, ...(item.before ? [item.before] : [])]);
  const tree = api("git/trees", "POST", {
    ...(tip ? { base_tree: tip } : {}),
    tree: [
      ...blobs.map(([name, sha]) => ({ path: `${folder}/${name}`, mode: "100644", type: "blob", sha })),
      ...gone.map((file) => ({ path: `${folder}/${file}`, mode: "100644", type: "blob", sha: null })),
      text("pictures.json", JSON.stringify(pictures, null, 2) + "\n"),
      text("README.md", `# Pull request ${number}\n\n${galleryOf(pictures, (file) => file)}\n`),
    ],
  }).sha;
  const commit = api("git/commits", "POST", {
    message: `docs: show pictures of pull request ${number}`,
    tree,
    parents: tip ? [tip] : [],
  }).sha;
  if (tip) api(`git/refs/heads/${branch}`, "PATCH", { sha: commit, force: false });
  else api("git/refs", "POST", { ref: `refs/heads/${branch}`, sha: commit });
  const { body } = api(`pulls/${number}`);
  const url = (file: string): string =>
    `https://github.com/${repository}/blob/${commit}/${folder}/${file}?raw=true`;
  api(`pulls/${number}`, "PATCH", { body: withGallery(body ?? "", galleryOf(pictures, url)) });
  return `https://github.com/${repository}/tree/${branch}/${folder}`;
}

const name = `${caption
  .toLowerCase()
  .replace(/[^a-z0-9]+/g, "-")
  .replace(/^-|-$/g, "")
  .slice(0, 60)}-${Date.now().toString(36)}`;
const blobs: [string, string][] = [];
const added: Picture = {
  caption,
  now: `${name}.webp`,
  ...(before === undefined ? {} : { before: `${name}-before.webp` }),
};
try {
  blobs.push([added.now, small(picture, added.now)]);
  if (before !== undefined) blobs.push([added.before!, small(before, added.before!)]);
  // Another agent can add its picture at the same moment. Then the branch moved, and we try again from its new tip.
  for (let attempt = 1; ; attempt++) {
    try {
      console.log(`Pull request ${number} shows "${caption}". Its gallery: ${publish()}`);
      break;
    } catch (error) {
      if (attempt === 4 || !`${error}`.includes("fast forward")) throw error;
    }
  }
} finally {
  rmSync(temporary, { recursive: true, force: true });
}
