// Finds faces that flicker: two faces that lie almost in one plane, so the card cannot tell which one is in front.

/** Triangles with their colors. Each list holds nine numbers for each triangle. */
export interface Faces {
  readonly places: ArrayLike<number>;
  readonly colors: ArrayLike<number>;
}

export interface Flicker {
  readonly parts: readonly [string, string];
  readonly place: Vector;
  /** Square metres. */
  readonly area: number;
  /** Metres between the two faces. */
  readonly gap: number;
}

type Vector = readonly [number, number, number];

/**
 * The smallest safe distance between two faces, in metres. In Godot, 2 mm still flicker at 900 m, which is the
 * farthest zoom, and 4 mm do not. The game can make a model smaller, down to 0.8 of its size: 5 mm become 4 mm.
 */
export const leastGap = 0.005;

const leastArea = 0.0005; // square metres: a smaller spot is not visible
const leastContrast = 0.03; // from 0 to 1: two faces of one color can change places and nobody sees it
const parallel = 0.995; // the cosine of six degrees: more, and the faces only cross in a thin line
const nearest = 0.4; // metres: no camera comes between two things that are nearer than this

const minus = (a: Vector, b: Vector): Vector => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
const dot = (a: Vector, b: Vector): number => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
const cross = (a: Vector, b: Vector): Vector => [
  a[1] * b[2] - a[2] * b[1],
  a[2] * b[0] - a[0] * b[2],
  a[0] * b[1] - a[1] * b[0],
];
const along = (a: Vector, way: Vector, far: number): Vector => [
  a[0] + way[0] * far,
  a[1] + way[1] * far,
  a[2] + way[2] * far,
];

interface Triangle {
  readonly part: string;
  readonly points: readonly [Vector, Vector, Vector];
  readonly colors: readonly [Vector, Vector, Vector];
  readonly way: Vector;
  readonly low: Vector;
  readonly high: Vector;
}

/**
 * The faces that flicker when these parts stand together. The game does not draw the back of a face, so only faces
 * that look the same way matter. A part in `loose` can go away, so it hides no face of another part.
 */
export function flickers(parts: Readonly<Record<string, Faces>>, loose: readonly string[] = []): Flicker[] {
  const triangles = Object.entries(parts).flatMap(([part, faces]) => read(part, faces));
  triangles.sort((a, b) => a.low[0] - b.low[0]);
  const found: Flicker[] = [];
  for (const [a, b] of neighbors(triangles)) {
    const shared = overlap(a, b);
    if (!shared || contrast(a, b, shared.middle) < leastContrast) continue;
    const hides = (part: string): boolean => part === a.part || part === b.part || !loose.includes(part);
    if (isSeen(shared.middle, a.way, triangles, hides))
      found.push({ parts: [a.part, b.part], place: shared.middle, area: shared.area, gap: shared.gap });
  }
  return found.sort((a, b) => b.area - a.area);
}

/** The pairs that look the same way and whose boxes touch. Flat lists of numbers make this many times faster. */
function* neighbors(triangles: readonly Triangle[]): Generator<[Triangle, Triangle]> {
  const list = (pick: (t: Triangle) => number): Float64Array => Float64Array.from(triangles, pick);
  const [x0, y0, z0] = [list((t) => t.low[0]), list((t) => t.low[1]), list((t) => t.low[2])];
  const [x1, y1, z1] = [list((t) => t.high[0]), list((t) => t.high[1]), list((t) => t.high[2])];
  const [wx, wy, wz] = [list((t) => t.way[0]), list((t) => t.way[1]), list((t) => t.way[2])];
  for (let i = 0; i < triangles.length; i++) {
    const [right, top, back] = [x1[i]! + leastGap, y1[i]! + leastGap, z1[i]! + leastGap];
    const [bottom, front] = [y0[i]! - leastGap, z0[i]! - leastGap];
    for (let j = i + 1; j < triangles.length && x0[j]! <= right; j++) {
      if (y0[j]! > top || y1[j]! < bottom || z0[j]! > back || z1[j]! < front) continue;
      if (wx[i]! * wx[j]! + wy[i]! * wy[j]! + wz[i]! * wz[j]! >= parallel)
        yield [triangles[i]!, triangles[j]!];
    }
  }
}

function read(part: string, { places, colors }: Faces): Triangle[] {
  const result: Triangle[] = [];
  for (let i = 0; i < places.length; i += 9) {
    const three = (list: ArrayLike<number>): [Vector, Vector, Vector] => [
      [list[i]!, list[i + 1]!, list[i + 2]!],
      [list[i + 3]!, list[i + 4]!, list[i + 5]!],
      [list[i + 6]!, list[i + 7]!, list[i + 8]!],
    ];
    const points = three(places);
    const [a, b, c] = points;
    const way = cross(minus(b, a), minus(c, a));
    const size = Math.hypot(...way);
    if (size / 2 < leastArea / 5) continue;
    result.push({
      part,
      points,
      colors: three(colors),
      way: [way[0] / size, way[1] / size, way[2] / size],
      low: [Math.min(a[0], b[0], c[0]), Math.min(a[1], b[1], c[1]), Math.min(a[2], b[2], c[2])],
      high: [Math.max(a[0], b[0], c[0]), Math.max(a[1], b[1], c[1]), Math.max(a[2], b[2], c[2])],
    });
  }
  return result;
}

/** The part of a polygon where `value` is not negative. `value` is linear. */
function clip(polygon: readonly Vector[], value: (point: Vector) => number): Vector[] {
  return polygon.flatMap((point, i) => {
    const before = polygon.at(i - 1)!;
    const [from, to] = [value(before), value(point)];
    const edge = from >= 0 === to >= 0 ? [] : [along(before, minus(point, before), from / (from - to))];
    return to >= 0 ? [...edge, point] : edge;
  });
}

/** The part of `a` that has `b` directly over or under it, nearer than the safe distance. */
function overlap(a: Triangle, b: Triangle): { middle: Vector; area: number; gap: number } | undefined {
  const lift = (point: Vector): number => dot(minus(point, b.points[0]), b.way);
  let shared: Vector[] = [...a.points];
  for (let i = 0; i < 3 && shared.length > 0; i++) {
    const from = b.points[i]!;
    const inward = cross(a.way, minus(b.points[(i + 1) % 3]!, from));
    shared = clip(shared, (point) => dot(minus(point, from), inward));
  }
  shared = clip(shared, (point) => leastGap - 1e-4 - lift(point));
  shared = clip(shared, (point) => leastGap - 1e-4 + lift(point));
  if (shared.length < 3) return undefined;
  let area = 0;
  let middle: Vector = [0, 0, 0];
  for (let i = 1; i < shared.length - 1; i++) {
    const [p, q, r] = [shared[0]!, shared[i]!, shared[i + 1]!];
    const piece = Math.hypot(...cross(minus(q, p), minus(r, p))) / 2;
    area += piece;
    middle = along(middle, [p[0] + q[0] + r[0], p[1] + q[1] + r[1], p[2] + q[2] + r[2]], piece / 3);
  }
  if (area < leastArea) return undefined;
  middle = [middle[0] / area, middle[1] / area, middle[2] / area];
  return { middle, area, gap: Math.abs(lift(middle)) };
}

function contrast(a: Triangle, b: Triangle, place: Vector): number {
  const [one, two] = [colorAt(a, place), colorAt(b, place)];
  return Math.max(...minus(one, two).map(Math.abs));
}

function colorAt({ points, colors, way }: Triangle, place: Vector): Vector {
  const [a, b, c] = points;
  const whole = dot(cross(minus(b, a), minus(c, a)), way);
  const second = dot(cross(minus(place, a), minus(c, a)), way) / whole;
  const third = dot(cross(minus(b, a), minus(place, a)), way) / whole;
  const from = along(colors[0], minus(colors[1], colors[0]), second);
  return along(from, minus(colors[2], colors[0]), third);
}

/** Can a camera see this place? It cannot when each line from the place soon meets the inside of a thing. */
function isSeen(
  place: Vector,
  way: Vector,
  triangles: readonly Triangle[],
  hides: (part: string) => boolean,
): boolean {
  const start = along(place, way, leastGap + 0.001);
  const near: Triangle[] = [];
  for (const t of triangles) {
    if (t.low[0] > start[0] + nearest) break;
    if (t.high[0] < start[0] - nearest || t.high[1] < start[1] - nearest || t.low[1] > start[1] + nearest)
      continue;
    if (t.high[2] > start[2] - nearest && t.low[2] < start[2] + nearest && hides(t.part)) near.push(t);
  }
  return directions.some((line) => {
    if (dot(line, way) < 0.2) return false;
    // A camera is over the ground, so it sees only a ceiling from below.
    if (way[1] > -0.5 && line[1] < 0) return false;
    return !near.some((t) => dot(t.way, line) > 0 && distance(start, line, t) < nearest);
  });
}

// Lines to all sides, with the same space between them.
const directions: readonly Vector[] = Array.from({ length: 60 }, (_, i) => {
  const y = 1 - (2 * i + 1) / 60;
  const [turn, wide] = [i * 2.399963, Math.sqrt(1 - y * y)];
  return [Math.cos(turn) * wide, y, Math.sin(turn) * wide];
});

function distance(start: Vector, line: Vector, { points: [a, b, c] }: Triangle): number {
  const [one, two] = [minus(b, a), minus(c, a)];
  const side = cross(line, two);
  const scale = dot(one, side);
  if (Math.abs(scale) < 1e-9) return Infinity;
  const from = minus(start, a);
  const u = dot(from, side) / scale;
  const other = cross(from, one);
  const v = dot(line, other) / scale;
  const far = dot(two, other) / scale;
  return u >= 0 && v >= 0 && u + v <= 1 && far > 0 ? far : Infinity;
}
