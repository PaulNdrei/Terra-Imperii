import { expect, test } from "bun:test";
import { Walk } from "../../../scripts/lib/walk.ts";

test("a person walks around a wall and up a step, but not through a gap that is too narrow", () => {
  const wall = (from: number, to: number): number[] => [
    from,
    0,
    0,
    to,
    0,
    0,
    to,
    2,
    0,
    from,
    0,
    0,
    to,
    2,
    0,
    from,
    2,
    0,
  ];
  const floor = (y: number): number[] => [-1, y, -2, 1, y, -2, 1, y, -1, -1, y, -2, 1, y, -1, -1, y, -1];
  const goal = (y: number) => ({ Work1: [0, y, -1.5] as const });
  const inside = [-2, 0, -2, -2, 0, 2, -2, 2, 2]; // it only makes the ground larger
  expect(new Walk([...wall(-1, 1), ...inside]).unreachable([0, 0, 1], goal(0))).toEqual([]);
  expect(new Walk([...wall(-1, 1), ...floor(0.3)]).unreachable([0, 0, 1], goal(0.3))).toEqual([]);
  expect(new Walk([...wall(-1, 1), ...floor(0.9)]).unreachable([0, 0, 1], goal(0.9))).toEqual(["Work1"]);
  const long = [...wall(-9, -0.15), ...wall(0.15, 9)];
  const box = [-9, 0, -9, -9, 0, 9, -9, 2, 9, -9, 0, -9, -9, 2, 9, -9, 2, -9];
  const other = box.map((v, i) => (i % 3 === 0 ? -v : v));
  const back = box.map((_, i) => box[i % 3 === 0 ? i + 2 : i % 3 === 2 ? i - 2 : i]!);
  expect(new Walk([...long, ...box, ...other, ...back]).unreachable([0, 0, 1], goal(0))).toEqual(["Work1"]);
});
