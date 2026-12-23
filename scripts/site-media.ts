// `bun run site-media`: downloads the videos of the web page into `site/media`. The site workflow does it before each
// publication, and you need it to see the whole page on your computer.
// `bun run site-media --upload`: puts new videos into the release. Do it before the merge of a new `site/media.json`.
import { join } from "node:path";
import { downloadMedia, uploadMedia } from "./lib/site-media.ts";

const site = join(import.meta.dirname, "..", "site");
const isUpload = process.argv.includes("--upload");
const files = isUpload ? uploadMedia(site) : await downloadMedia(site);
console.log(
  files.length === 0
    ? "All videos are there already."
    : `${isUpload ? "Uploaded" : "Downloaded"} ${files.join(", ")}.`,
);
