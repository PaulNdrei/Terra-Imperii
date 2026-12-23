// `TERRA_RELEASE_SIGNING_KEY=<pem> bun scripts/sign-release.ts <folder> <version>`: writes SHA256SUMS
// and SHA256SUMS.sig for the release files. It fails when the key does not match the key in the game.
import { createPrivateKey } from "node:crypto";
import { readFileSync, writeFileSync } from "node:fs";
import { join } from "node:path";
import { checksumsText, releaseAssets, signatureIsValid, signChecksums } from "./lib/release-files.ts";

const [folder, version] = process.argv.slice(2);
const pem = process.env["TERRA_RELEASE_SIGNING_KEY"];
if (folder === undefined || version === undefined || !pem) {
  console.error("Usage: TERRA_RELEASE_SIGNING_KEY=<pem> bun scripts/sign-release.ts <folder> <version>");
  process.exit(2);
}
const source = readFileSync(join(import.meta.dirname, "..", "src", "Updates", "ReleaseKey.cs"), "utf8");
const publicKey = /const string Public = "([^"]+)"/.exec(source)?.[1];
if (publicKey === undefined) throw new Error("src/Updates/ReleaseKey.cs has no public key.");
const text = checksumsText(
  version,
  releaseAssets.map((name) => ({ name, bytes: readFileSync(join(folder, name)) })),
);
const signature = signChecksums(text, createPrivateKey(pem));
if (!signatureIsValid(text, signature, publicKey)) {
  throw new Error("The signing key does not match the public key in the game.");
}
writeFileSync(join(folder, "SHA256SUMS"), text);
writeFileSync(join(folder, "SHA256SUMS.sig"), `${signature}\n`);
console.log(`Signed version ${version}.`);
