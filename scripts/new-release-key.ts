// `bun run new-release-key`: only the person runs it, one time. It makes the key that signs the
// releases, sends the private half straight to a GitHub secret, and writes the public half in the
// code. It never prints or saves the private half.
import { generateKeyPairSync } from "node:crypto";
import { readFileSync, writeFileSync } from "node:fs";
import { join } from "node:path";
import { noKeyYet, withPublicKey } from "./lib/release-key.ts";

const secret = "TERRA_RELEASE_SIGNING_KEY";
const repository = "guplem/Terra-Imperii";
const file = join(import.meta.dirname, "..", "src", "Updates", "ReleaseKey.cs");

const source = readFileSync(file, "utf8");
if (!noKeyYet(source)) {
  console.error("A release key already exists. A new key would stop the updates of every installed game.");
  process.exit(1);
}
const { privateKey, publicKey } = generateKeyPairSync("ec", { namedCurve: "prime256v1" });
const stored = Bun.spawnSync(["gh", "secret", "set", secret, "--repo", repository], {
  stdin: Buffer.from(privateKey.export({ format: "pem", type: "pkcs8" })),
  stdout: "inherit",
  stderr: "inherit",
});
if (stored.exitCode !== 0) {
  console.error("GitHub did not store the key. Nothing changed. Run the command again.");
  process.exit(1);
}
writeFileSync(
  file,
  withPublicKey(source, publicKey.export({ format: "der", type: "spki" }).toString("base64")),
);
console.log("Done. GitHub holds the secret key, and the public key is in src/Updates/ReleaseKey.cs.");
