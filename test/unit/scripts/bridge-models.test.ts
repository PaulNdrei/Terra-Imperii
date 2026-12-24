import { expect, test } from "bun:test";
import { readFileSync } from "node:fs";
import { join } from "node:path";
import { allModels } from "../../../scripts/lib/model-sets.ts";
import { readModel } from "../../../scripts/lib/models.ts";

const root = join(import.meta.dirname, "..", "..", "..");
const models = join(root, "src", "Game", "Buildings", "Models");
const bridges = allModels(join(root, "art", "buildings")).filter((name) => name.endsWith("bridge"));

test.each(bridges)("the spans of %s meet, and its piles reach the ground of the river", (name) => {
  const { pieces } = readModel(readFileSync(join(models, `${name}.glb`)));
  const deepest = 4.5;
  for (const [piece, { low, high }] of Object.entries(pieces)) {
    const length = piece.startsWith("Ramp") ? 2 : 4;
    if (/Floor|Rail|Beams/.test(piece)) {
      expect(low[2]).toBeWithin(-0.2, 0.05);
      expect(high[2]).toBeWithin(length - 0.05, length + 0.2);
    }
    if (piece.startsWith("Piles")) expect(low[1]).toBeLessThan(-deepest);
  }
});
