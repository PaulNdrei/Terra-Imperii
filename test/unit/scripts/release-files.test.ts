import { expect, test } from "bun:test";
import { generateKeyPairSync } from "node:crypto";
import { checksumsText, signatureIsValid, signChecksums } from "../../../scripts/lib/release-files.ts";

const text = checksumsText("0.2.0", [{ name: "a.zip", bytes: Buffer.from("abc") }]);

test("the checksums name the version and each file", () => {
  expect(text).toBe(
    "# version 0.2.0\nba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad  a.zip\n",
  );
});

test("a signature is valid only for its own text and key", () => {
  const [mine, other] = [0, 1].map(() => generateKeyPairSync("ec", { namedCurve: "prime256v1" }));
  const publicKey = (pair: typeof mine) =>
    pair!.publicKey.export({ format: "der", type: "spki" }).toString("base64");
  const signature = signChecksums(text, mine!.privateKey);
  expect(signatureIsValid(text, signature, publicKey(mine))).toBe(true);
  expect(signatureIsValid(`${text} `, signature, publicKey(mine))).toBe(false);
  expect(signatureIsValid(text, signature, publicKey(other))).toBe(false);
});
