// The building models: which scripts exist, and what a finished GLB file must hold.
import { basename } from "node:path";

const modelTools = ["build", "preview", "scenery"];

/** The names of the buildings: one script for each, beside the shared tools. */
export function modelNames(files: readonly string[]): string[] {
  return files
    .filter((file) => file.endsWith(".py"))
    .map((file) => basename(file, ".py"))
    .filter((name) => !modelTools.includes(name))
    .sort();
}

/** No name means every model. */
export function pickModels(known: readonly string[], wanted: readonly string[]): string[] {
  const unknown = wanted.filter((name) => !known.includes(name));
  if (unknown.length > 0)
    throw new Error(`Unknown model "${unknown.join(", ")}". Choose from: ${known.join(", ")}.`);
  return wanted.length === 0 ? [...known] : known.filter((name) => wanted.includes(name));
}

type Vector = readonly [number, number, number];

interface Gltf {
  readonly nodes: readonly { name: string; mesh?: number; translation?: Vector; children?: number[] }[];
  readonly meshes: readonly {
    primitives: readonly { indices: number; attributes: Record<string, number>; material?: number }[];
  }[];
  readonly accessors: readonly { count: number; min?: Vector; max?: Vector }[];
  readonly materials?: readonly { doubleSided?: boolean }[];
  readonly images?: readonly unknown[];
}

export interface Piece {
  readonly triangles: number;
  readonly low: Vector;
  readonly high: Vector;
  readonly painted: boolean;
}

export interface Model {
  readonly pieces: Record<string, Piece>;
  readonly markers: Record<string, Vector>;
  readonly materials: number;
  readonly images: number;
}

/** Reads the header of a GLB file. It needs no vertex, because glTF stores the size of each mesh. */
export function readModel(bytes: Uint8Array): Model {
  const view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
  if (view.getUint32(0, true) !== 0x46546c67) throw new Error("This is not a GLB file.");
  const json = new TextDecoder().decode(bytes.subarray(20, 20 + view.getUint32(12, true)));
  const gltf = JSON.parse(json) as Gltf;
  const pieces: Record<string, Piece> = {};
  const markers: Record<string, Vector> = {};
  for (const node of gltf.nodes) {
    if (node.mesh === undefined) {
      markers[node.name] = node.translation ?? [0, 0, 0];
      continue;
    }
    const parts = gltf.meshes[node.mesh]!.primitives;
    const places = parts.map((part) => gltf.accessors[part.attributes["POSITION"]!]!);
    const edge = (pick: (...values: number[]) => number, side: "min" | "max"): Vector => [
      pick(...places.map((place) => place[side]![0])),
      pick(...places.map((place) => place[side]![1])),
      pick(...places.map((place) => place[side]![2])),
    ];
    pieces[node.name] = {
      triangles: parts.reduce((sum, part) => sum + gltf.accessors[part.indices]!.count / 3, 0),
      low: edge(Math.min, "min"),
      high: edge(Math.max, "max"),
      painted: parts.every((part) => part.attributes["COLOR_0"] !== undefined),
    };
  }
  return { pieces, markers, materials: gltf.materials?.length ?? 0, images: gltf.images?.length ?? 0 };
}
