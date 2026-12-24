// Can a person walk through a model? The answer comes from its triangles, on a grid of small columns.
const cell = 0.1;
const radius = 0.25;
const height = 1.7;
const stepUp = 0.35;
const margin = 2.5; // free ground around the building

type Point = readonly [number, number, number];
type Polygon = number[]; // x, y, z of each corner, one after the other

/** The part of a polygon where the axis is over the line, or under it. */
function cut(polygon: Polygon, axis: 0 | 2, line: number, over: boolean): Polygon {
  const result: Polygon = [];
  const side = over ? 1 : -1;
  for (let i = 0, j = polygon.length - 3; i < polygon.length; j = i, i += 3) {
    const [a, b] = [(polygon[j + axis]! - line) * side, (polygon[i + axis]! - line) * side];
    if (a >= 0 !== b >= 0) {
      const t = a / (a - b);
      for (let k = 0; k < 3; k++) result.push(polygon[j + k]! + (polygon[i + k]! - polygon[j + k]!) * t);
    }
    if (b >= 0) result.push(polygon[i]!, polygon[i + 1]!, polygon[i + 2]!);
  }
  return result;
}

function range(polygon: Polygon, axis: number): [number, number] {
  let [low, high] = [Infinity, -Infinity];
  for (let i = axis; i < polygon.length; i += 3) {
    low = Math.min(low, polygon[i]!);
    high = Math.max(high, polygon[i]!);
  }
  return [low, high];
}

export class Walk {
  private readonly columns = new Map<number, number[]>(); // low and high of each surface in a column
  private readonly near: number[] = [];
  private readonly free = new Map<number, boolean>();
  private limit = 0;

  /**
   * triangles holds nine numbers for each triangle. Over the ceiling, no part can touch a person: raise it for a building
   * with a higher floor.
   */
  constructor(triangles: ArrayLike<number>, ceiling = 3.6) {
    for (let i = 0; i < triangles.length; i += 9) {
      if (Math.min(triangles[i + 1]!, triangles[i + 4]!, triangles[i + 7]!) > ceiling) continue;
      this.add(Array.prototype.slice.call(triangles, i, i + 9) as Polygon);
    }
    const reach = Math.ceil(radius / cell);
    for (let x = -reach; x <= reach; x++)
      for (let z = -reach; z <= reach; z++)
        if (Math.hypot(x, z) * cell <= radius) this.near.push(this.key(x, z) - this.key(0, 0));
    this.limit += Math.ceil(margin / cell);
  }

  private key(x: number, z: number): number {
    return (x + 2048) * 4096 + z + 2048;
  }

  private add(triangle: Polygon): void {
    const [left, right] = range(triangle, 0).map((v) => Math.floor(v / cell)) as [number, number];
    for (let x = left; x <= right; x++) {
      const strip =
        left === right ? triangle : cut(cut(triangle, 0, x * cell, true), 0, (x + 1) * cell, false);
      if (strip.length === 0) continue;
      const [back, front] = range(strip, 2).map((v) => Math.floor(v / cell)) as [number, number];
      for (let z = back; z <= front; z++) {
        const piece = back === front ? strip : cut(cut(strip, 2, z * cell, true), 2, (z + 1) * cell, false);
        if (piece.length === 0) continue;
        const key = this.key(x, z);
        const column = this.columns.get(key) ?? [];
        column.push(...range(piece, 1));
        this.columns.set(key, column);
        this.limit = Math.max(this.limit, Math.abs(x), Math.abs(z));
      }
    }
  }

  /** The surface under a person who comes from the height `from`. The ground is at zero. */
  private floor(key: number, from: number): number {
    const column = this.columns.get(key);
    let best = 0;
    if (column === undefined) return best;
    for (let i = 1; i < column.length; i += 2)
      if (column[i]! <= from + stepUp) best = Math.max(best, column[i]!);
    return best;
  }

  private hasRoom(key: number, floor: number): boolean {
    const name = key * 1000 + Math.round(floor * 50);
    let answer = this.free.get(name);
    if (answer === undefined) {
      answer = this.near.every((shift) => {
        const column = this.columns.get(key + shift);
        if (column === undefined) return true;
        for (let i = 0; i < column.length; i += 2)
          if (column[i + 1]! > floor + stepUp + 0.05 && column[i]! < floor + height) return false;
        return true;
      });
      this.free.set(name, answer);
    }
    return answer;
  }

  /** The names of the places that a person cannot reach on foot from the start. */
  unreachable(start: Point, places: Readonly<Record<string, Point>>): string[] {
    const at = (point: Point): number => this.key(Math.floor(point[0] / cell), Math.floor(point[2] / cell));
    const open: [number, number][] = [[at(start), this.floor(at(start), start[1])]];
    const seen = new Map<number, number[]>();
    while (open.length > 0) {
      const [key, floor] = open.pop()!;
      const [x, z] = [Math.floor(key / 4096) - 2048, (key % 4096) - 2048];
      if (Math.max(Math.abs(x), Math.abs(z)) > this.limit) continue;
      const levels = seen.get(key) ?? [];
      if (levels.some((level) => Math.abs(level - floor) < 0.05) || !this.hasRoom(key, floor)) continue;
      seen.set(key, [...levels, floor]);
      for (const next of [key + 4096, key - 4096, key + 1, key - 1]) {
        const below = this.floor(next, floor);
        if (floor - below <= stepUp) open.push([next, below]);
      }
    }
    return Object.keys(places).filter((name) => {
      const place = places[name]!;
      return !(seen.get(at(place)) ?? []).some((level) => Math.abs(level - place[1]) < 0.2);
    });
  }
}
