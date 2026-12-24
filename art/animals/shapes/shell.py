"""One closed skin around a `Body`, with a wanted number of triangles. So no seam can open when the animal moves."""

import bpy
import numpy as np

COARSE = 4  # small steps of the grid in a large one
CHUNK = 12000


def _field(body, points):
    return np.concatenate([body.distance(points[i : i + CHUNK]) for i in range(0, len(points), CHUNK)])


def _grid(body, low, high, step):
    """The distance at each point of a grid. Far from the skin, only the sign is right."""
    count = np.ceil((high - low) / (step * COARSE)).astype(int) + 1
    corners = np.stack(np.meshgrid(*[np.arange(c) for c in count], indexing="ij"), axis=-1)
    rough = _field(body, low + corners.reshape(-1, 3) * step * COARSE).reshape(count)
    fine = (count - 1) * COARSE + 1
    values = np.kron(rough, np.ones((COARSE,) * 3))[: fine[0], : fine[1], : fine[2]]
    # A cell needs the small steps when the skin can be in it.
    near = np.abs(rough) < step * COARSE * 1.9
    mask = np.kron(near, np.ones((COARSE,) * 3, bool))[: fine[0], : fine[1], : fine[2]]
    for axis in range(3):  # a large point also speaks for the small ones before it
        mask |= np.roll(mask, -(COARSE - 1), axis) | np.roll(mask, -(COARSE // 2), axis)
    spots = np.argwhere(mask)
    values[mask] = _field(body, low + spots * step)
    return values


def _nets(values):
    """Surface nets: one point in each cell that the skin crosses, and a face around each edge that it cuts."""
    inside = values < 0
    offsets = np.array([(i, j, k) for i in (0, 1) for j in (0, 1) for k in (0, 1)])
    cells = tuple(s - 1 for s in values.shape)
    corner = np.stack([values[o[0] : o[0] + cells[0], o[1] : o[1] + cells[1], o[2] : o[2] + cells[2]] for o in offsets], axis=-1)
    some = (corner < 0).any(-1) & (corner >= 0).any(-1)
    where = np.argwhere(some)
    v = corner[some]
    total, count = np.zeros((len(where), 3)), np.zeros(len(where))
    for a in range(8):
        for b in range(a + 1, 8):
            if np.abs(offsets[a] - offsets[b]).sum() == 1:
                cut = (v[:, a] < 0) != (v[:, b] < 0)
                t = np.where(cut, v[:, a] / np.where(cut, v[:, a] - v[:, b], 1), 0)[:, None]
                total += cut[:, None] * (offsets[a] + (offsets[b] - offsets[a]) * t)
                count += cut
    points = where + total / count[:, None]
    number = np.full(cells, -1)
    number[some] = np.arange(len(where))
    faces = []
    for axis in range(3):
        b, c = (axis + 1) % 3, (axis + 2) % 3
        one = np.moveaxis(inside, (axis, b, c), (0, 1, 2))
        near = np.moveaxis(number, (axis, b, c), (0, 1, 2))
        cut = one[:-1, 1:-1, 1:-1] != one[1:, 1:-1, 1:-1]
        i, j, k = np.nonzero(cut)
        quad = np.stack([near[i, j, k], near[i, j + 1, k], near[i, j + 1, k + 1], near[i, j, k + 1]], axis=1)
        out = one[i, j + 1, k + 1]  # the skin looks away from the inside
        quad[~out] = quad[~out][:, ::-1]
        faces.append(quad)
    return points, np.concatenate(faces)


def even_skin(body, low, high, step, keep):
    """The points and the faces of the skin in squares of about the size `step`, so each line of the body is soft.
    `keep(points)` says which part of the body is wanted. One row of points lies on the middle of the back.
    """
    low = np.array(low, float)
    low[0] = -(np.ceil(-low[0] / step) + 0.5) * step
    points, faces = _nets(_grid(body, low, high, step))
    points = low + points * step
    ends = np.concatenate([faces, np.roll(faces, -1, axis=1)]).reshape(2, -1)
    count = np.bincount(ends[0], minlength=len(points))[:, None]
    for _ in range(6):
        # Each point goes to the middle of its neighbors, and then back to the skin.
        middle = np.zeros_like(points)
        np.add.at(middle, ends[0], points[ends[1]])
        points = points + (middle / np.maximum(count, 1) - points) * 0.5
        points = onto(body, points)
    used, faces = np.unique(faces[keep(points)[faces].any(1)], return_inverse=True)
    return points[used], faces.reshape(-1, 4)


def onto(body, points):
    for _ in range(3):
        points = points - body.normal(points) * body.distance(points)[:, None]
    return points


def reduced(body, points, faces, triangles, dense):
    """The same skin with fewer triangles. `dense(points)` says, from 0 to 1, where it needs more points: the places
    that bend, and those with a clear edge between two colors.
    """
    mesh = bpy.data.meshes.new("Shell")
    mesh.from_pydata([tuple(p) for p in points], [], [tuple(int(i) for i in f) for f in faces])
    thing = bpy.data.objects.new("Shell", mesh)
    bpy.context.scene.collection.objects.link(thing)
    group = thing.vertex_groups.new(name="Free")
    for i, share in enumerate(dense(points)):
        group.add([i], 1 - float(share), "REPLACE")
    small = thing.modifiers.new("Small", "DECIMATE")
    small.ratio = min(1.0, triangles / (len(faces) * 2))
    small.vertex_group, small.vertex_group_factor = "Free", 1.5
    small.use_symmetry, small.symmetry_axis = True, "X"
    small.use_collapse_triangulate = True
    done = thing.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    points = np.array([v.co for v in done.vertices])
    faces = [tuple(p.vertices) for p in done.polygons]
    bpy.data.objects.remove(thing)
    bpy.data.meshes.remove(mesh)
    # A reduced point lies a little under the skin.
    return onto(body, points), faces
