import { expect, test } from "bun:test";
import { readFileSync } from "node:fs";
import { join } from "node:path";
import { trianglesOf } from "../../../scripts/lib/models.ts";

const models = join(import.meta.dirname, "..", "..", "..", "src", "Game", "Buildings", "Models");

// The middle of each door in a wall of poles, clay or stone: x, floor and z. The walk test does not see a thin pole in one.
const doors: Record<string, (readonly [x: number, floor: number, z: number])[]> = {
  "maya/house": [
    [0, 0.3, 0.8],
    [0, 0.3, -3.5],
  ],
  "maya/palace": [
    [0, 0.99, 0.85],
    [4.75, 0.99, 0.85],
    [-4.75, 0.99, 0.85],
  ],
  "maya/round-store": [[0, 0.6, 1.85]],
  "maya/temple": [[0, 6.2, -0.5]],
};

test.each(Object.keys(doors))("nothing stands in a door of %s, also while people build it", (name) => {
  const bytes = readFileSync(join(models, `${name}.glb`));
  for (const piece of ["Body", "Stage2", "Stage3"]) {
    const values = trianglesOf(bytes, [piece]);
    for (const [x, floor, z] of doors[name]!) {
      const [low, high] = [
        [x - 0.42, floor + 0.1, z - 0.15],
        [x + 0.42, floor + 1.6, z + 0.15],
      ];
      let inside = 0;
      for (let i = 0; i < values.length; i += 9) {
        const over = [0, 1, 2].every((axis) => {
          const at = [0, 3, 6].map((corner) => values[i + corner + axis]!);
          return Math.max(...at) > low[axis]! && Math.min(...at) < high[axis]!;
        });
        if (over) inside++;
      }
      expect([piece, x, z, inside]).toEqual([piece, x, z, 0]);
    }
  }
});
