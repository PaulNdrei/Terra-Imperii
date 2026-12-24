import { expect, test } from "bun:test";
import { readFileSync } from "node:fs";
import { join } from "node:path";
import { licensesFile, licensesText, runtimePackageOf } from "../../../scripts/lib/licenses.ts";

const text = licensesText({
  game: "Terms of the game",
  engine: {
    license: "Terms of Godot\r\n",
    copyright: [
      {
        name: "Bullet",
        parts: [
          { files: ["a.cpp"], copyright: ["2011, Ole Kniemeyer", "2014, Godot"], license: "Expat and Zlib" },
          { files: ["b.cpp"], copyright: ["2003, Erwin Coumans"], license: "Zlib" },
        ],
      },
    ],
    licenses: { Expat: "Text of Expat", Zlib: "Text of Zlib" },
  },
  runtime: { license: "Terms of .NET", notices: "Notices of .NET" },
});

test("the file has each license, each owner of a library and each notice, with the game first", () => {
  const parts = [
    "Terms of the game",
    "Terms of Godot",
    "Bullet",
    "Copyright 2011, Ole Kniemeyer",
    "Copyright 2014, Godot",
    "License: Expat and Zlib",
    "Copyright 2003, Erwin Coumans",
    "Text of Expat",
    "Text of Zlib",
    "Terms of .NET",
    "Notices of .NET",
  ];
  const places = parts.map((part) => text.indexOf(part));
  expect(places).not.toContain(-1);
  expect(places).toEqual(places.toSorted((a, b) => a - b));
});

test("the file has one kind of line end, also with texts from Windows", () => {
  expect(text).not.toContain("\r");
});

test("the notices of .NET come from the package that the export contains", () => {
  const libraries = {
    "Terra.Game/1.0.0": {},
    "runtimepack.Microsoft.NETCore.App.Runtime.win-x64/10.0.16": {},
  };
  expect(runtimePackageOf(JSON.stringify({ libraries }))).toBe(
    "microsoft.netcore.app.runtime.win-x64/10.0.16",
  );
  expect(() => runtimePackageOf('{"libraries":{}}')).toThrow(/runtime/);
});

test("the page of credits opens the file that the build writes", () => {
  const credits = readFileSync(join(import.meta.dirname, "../../../src/Play/Words/Credits.cs"), "utf8");
  expect(credits).toContain(`"${licensesFile}"`);
});
