import { expect, test } from "bun:test";
import { pythonWithNumpy } from "../../../scripts/lib/python.ts";

test("a Python without numpy is not enough, so the next one gets a try", () => {
  expect(pythonWithNumpy((program) => program === "python")).toBe("python");
});

test("no Python is an answer, not an error, because most machines do not build music", () => {
  expect(pythonWithNumpy(() => false)).toBeUndefined();
});
