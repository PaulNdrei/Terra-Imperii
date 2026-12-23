import { expect, test } from "bun:test";
import { assetName, withVersion } from "../../../scripts/lib/build-plan.ts";

test("the asset names are the ones that installed games look for", () => {
  expect([assetName("windows"), assetName("linux")]).toEqual([
    "terra-imperii-windows-x64.zip",
    "terra-imperii-linux-x64.zip",
  ]);
});

test("the build version goes into the project settings", () => {
  expect(withVersion('a=1\nconfig/version="0.0.0"\nb=2', "1.4.0")).toBe('a=1\nconfig/version="1.4.0"\nb=2');
});

test("project settings with no version line are an error", () => {
  expect(() => withVersion("a=1", "1.4.0")).toThrow(/config\/version/);
});
