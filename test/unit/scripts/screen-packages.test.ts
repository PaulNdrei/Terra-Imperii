import { expect, test } from "bun:test";
import { installPackages, type Steps } from "../../../scripts/lib/screen-packages.ts";

// Writes down each step. `works` holds the steps that succeed.
function installWith(...works: string[]): { steps: string[]; error: string } {
  const steps: string[] = [];
  const take = (step: string): boolean => {
    steps.push(step);
    return works.includes(step);
  };
  const machine: Steps = {
    installKept: () => take("kept"),
    download: (seconds) => take(seconds === undefined ? "download" : `download in ${seconds} s`),
    useNextServer: () => void take("next server"),
  };
  try {
    installPackages(machine);
    return { steps, error: "" };
  } catch (error) {
    return { steps, error: String(error) };
  }
}

test("packages of an earlier run need no network", () => {
  expect(installWith("kept")).toEqual({ steps: ["kept"], error: "" });
});

test("a slow server gives its place to the next one", () => {
  const { steps } = installWith("download");
  expect(steps).toEqual(["kept", "download in 60 s", "next server", "download in 60 s", "download", "kept"]);
});

test("a fast server is the only one", () => {
  expect(installWith("download in 60 s").steps).toEqual(["kept", "download in 60 s", "kept"]);
});

test("packages that do not install stop the job", () => {
  expect(installWith("download in 60 s").error).toContain("do not install");
});

test("no server at all stops the job", () => {
  expect(installWith().error).toContain("No server");
});
