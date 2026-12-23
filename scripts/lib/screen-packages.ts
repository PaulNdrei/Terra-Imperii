// The packages that let a Linux machine with no screen and no graphics card draw the game. The server of Ubuntu near
// GitHub sometimes sends 27 kB in a second and not 2 MB, and then the download needs 15 minutes. So a job keeps the
// packages, and it leaves a slow server.
import { copyFileSync, globSync, mkdirSync, mkdtempSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { basename, join } from "node:path";

const packages = ["xvfb", "mesa-vulkan-drivers"];
// A usual download needs 10 seconds, and a slow day 30.
const secondsForEachServer = 60;

export interface Steps {
  /** Installs with no network. It is false when a package is missing. */
  installKept(): boolean;
  /** Downloads and keeps the packages. It is false after an error, or when the time is over. */
  download(mostSeconds?: number): boolean;
  useNextServer(): void;
}

export function installPackages(machine: Steps): void {
  if (machine.installKept()) return;
  const isDownloaded = (): boolean => {
    if (machine.download(secondsForEachServer)) return true;
    console.warn("WARNING: the package server is too slow or broken. The next server gets a try.");
    machine.useNextServer();
    // When both are slow, a slow answer is better than none.
    return machine.download(secondsForEachServer) || machine.download();
  };
  if (!isDownloaded()) throw new Error("No server gives the packages.");
  if (!machine.installKept()) throw new Error("The downloaded packages do not install.");
}

/** The real steps, for Ubuntu. `kept` is the folder that the job saves for the next one. */
export function ubuntu(kept: string): Steps {
  const run = (...command: string[]): boolean =>
    Bun.spawnSync(["sudo", ...command], { stdout: "inherit", stderr: "inherit" }).exitCode === 0;
  // Apt writes files here that only it can read, so it is not the kept folder. A second try continues a half file.
  const work = mkdtempSync(join(tmpdir(), "terra-packages-"));
  mkdirSync(join(work, "partial"));
  const install = ["apt-get", "install", "-y", "--no-install-recommends"];
  return {
    installKept() {
      const files = globSync(join(kept, "*.deb"));
      // Not apt: with a file, it still wants the same package of the server when that one is built for a newer processor.
      if (files.length > 0) return run("dpkg", "--install", ...files);
      // A machine can already have all packages.
      return run(...install, "--no-download", ...packages);
    },
    download(mostSeconds = 0) {
      const script = `apt-get update && ${install.join(" ")} --download-only -o Dir::Cache::Archives="$0" ${packages.join(" ")}`;
      // For `timeout`, 0 is no limit. It ends only a download, so no package stays half installed.
      if (!run("timeout", String(mostSeconds), "sh", "-c", script, work)) return false;
      rmSync(kept, { recursive: true, force: true });
      mkdirSync(kept, { recursive: true });
      for (const file of globSync(join(work, "*.deb"))) copyFileSync(file, join(kept, basename(file)));
      return true;
    },
    // The machines of GitHub list their servers in this file. The first one is near and usually the fastest.
    useNextServer: () => void run("sed", "-i", "/azure/d", "/etc/apt/apt-mirrors.txt"),
  };
}
