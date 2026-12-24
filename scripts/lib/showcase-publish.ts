// Publishes the new files of `site/media`: a branch, a commit, the videos in the release, and a pull request that merges
// by itself. It never records, so an agent can look at the pictures first.
import { existsSync } from "node:fs";
import { join } from "node:path";
import { uploadMedia } from "./site-media.ts";

/**
 * Why this copy cannot publish, or null. `changed` are the paths that git shows as changed. `isInMain` says that the
 * recorded game is a commit of main. A record takes about half an hour, and main can go on in this time.
 */
export function refusal(copy: {
  isInMain: boolean;
  changed: readonly string[];
  hasSheet: boolean;
}): string | null {
  if (!copy.hasSheet)
    return "There is no sheet. Run `bun run showcase` first, and look at captures/showcase/sheet.jpg.";
  if (!copy.isInMain)
    return "This copy has a commit that is not in origin/main. Make a new copy of main, and record again.";
  const other = copy.changed.filter((path) => !/^site\/(media\/|media\.json$)/.test(path));
  if (other.length > 0) return `These files have other changes: ${other.join(", ")}.`;
  return null;
}

function run(root: string, ...words: string[]): string {
  const result = Bun.spawnSync(words, { cwd: root, stdin: "ignore" });
  if (result.exitCode !== 0)
    throw new Error(`"${words.slice(0, 3).join(" ")}" failed: ${result.stderr.toString()}`);
  return result.stdout.toString().trim();
}

export async function publish(root: string, results: string): Promise<void> {
  const git = (...words: string[]) => run(root, "git", ...words);
  const gh = (...words: string[]) => run(root, "gh", ...words);
  git("fetch", "--quiet", "origin", "main");
  const changed = git("-c", "core.quotepath=off", "status", "--porcelain", "--untracked-files=all")
    .split("\n")
    .filter((line) => line !== "")
    .map((line) => line.replace(/^\s*\S+\s+/, ""));
  const why = refusal({
    isInMain: git("rev-list", "--count", "origin/main..HEAD") === "0",
    changed,
    hasSheet: existsSync(join(results, "sheet.jpg")),
  });
  if (why !== null) {
    console.error(why);
    process.exit(1);
  }
  if (changed.length === 0) {
    console.log("Nothing looks different, so there is nothing to publish.");
    return;
  }

  const game = git("rev-parse", "--short", "HEAD");

  // The videos go first. A page without its videos must never reach main.
  uploadMedia(join(root, "site"));
  const branch = `showcase-${new Date().toISOString().slice(0, 16).replace(/\D/g, "")}`;
  const title = "docs: show the game on the web page as it looks now";
  git("switch", "--quiet", "--create", branch);
  git("add", "site/media", "site/media.json");
  git("commit", "--quiet", "-m", title);
  git("push", "--quiet", "--set-upstream", "origin", branch);
  const files = changed.map((path) => `- \`${path}\``).join("\n");
  const body = `\`bun run showcase\` made these files again from the game of ${game}. An agent looked at the sheet with the old and the new pictures.\n\n${files}`;
  console.log(gh("pr", "create", "--base", "main", "--head", branch, "--title", title, "--body", body));
  gh("pr", "merge", branch, "--auto", "--merge");
}
