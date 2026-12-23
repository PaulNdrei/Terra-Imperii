import { expect, test } from "bun:test";
import { noKeyYet, withPublicKey } from "../../../scripts/lib/release-key.ts";

const empty = 'public const string Public = "";';

test("the public key goes into the code once", () => {
  const filled = withPublicKey(empty, "MFkw+/=");
  expect(filled).toBe('public const string Public = "MFkw+/=";');
  expect(noKeyYet(empty)).toBe(true);
  expect(noKeyYet(filled)).toBe(false);
});

test("a key never replaces another key", () => {
  expect(() => withPublicKey(withPublicKey(empty, "AAAA"), "BBBB")).toThrow(/already/);
});
