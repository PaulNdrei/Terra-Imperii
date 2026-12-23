"""Low roofs of broad flat tiles. The covers between them are narrow and pointed, so they never look like Roman ones.

A roof is a `Pitch`: a plane that rises from an eave. A `slope` covers any convex shape on it, so the roofs of a house can
fall to its court and meet in a valley.
"""

import math

from mathutils import Vector

from kit.roofs import _clip

from . import palette as g

SLAB = 0.08


class Pitch:
    """The plane through the eave point `at`, which rises along `way` (a direction in degrees) by `rise` for each metre."""

    def __init__(self, at, way, rise, z):
        a = math.radians(way)
        self.at, self.up, self.rise, self.low = Vector(at), Vector((math.cos(a), math.sin(a))), rise, z
        self.along = Vector((self.up.y, -self.up.x))  # to the right, seen from the eave

    def z(self, x, y):
        return self.low + (Vector((x, y)) - self.at).dot(self.up) * self.rise

    def on(self, x, y, lift=0.0):
        return Vector((x, y, self.z(x, y) + lift))

    def flat(self, x, y):
        """The place along the eave, and the way up in the plan."""
        d = Vector((x, y)) - self.at
        return d.dot(self.along), d.dot(self.up)


def slope(part, pitch, shape, tile=(0.66, 0.95), colors=None, covers=None, trim=None, bare=(), tails=1.1, join=2):
    """Tiles on a convex shape: its corners in the plan, turning left. bare lists the edges with no board.

    join draws that many flat tiles as one. The covers between them stay.
    """
    colors, covers = colors or g.TILES, covers or g.COVERS
    stretch = math.hypot(1, pitch.rise)
    points = [pitch.flat(*p) for p in shape]
    left, right = min(p[0] for p in points), max(p[0] for p in points)
    low, high = min(p[1] for p in points), max(p[1] for p in points)
    edges = []
    for (ax, ay), (bx, by) in zip(points, points[1:] + points[:1]):
        # The half plane on the left of the edge, in metres along the slope.
        nx, ny = -(by - ay), bx - ax
        size = math.hypot(nx, ny)
        edges.append((nx / size, ny / size / stretch, -(nx * ax + ny * ay) / size))
    cols, rows = max(1, round((right - left) / tile[0])), max(1, round((high - low) * stretch / tile[1]))
    wide, tall = (right - left) / cols, (high - low) * stretch / rows
    u_way = Vector((*pitch.along, 0))
    v_way = Vector((*pitch.up, pitch.rise)).normalized()
    out = u_way.cross(v_way)
    origin = Vector((*pitch.at, pitch.low)) + out * SLAB

    def put(points, shade):
        points = [Vector(p) for p in points]
        flat = (points[1] - points[0]).cross(points[2] - points[0])
        kept, _ = _clip(points, [flat] * len(points), edges)
        if len(kept) > 2:
            part.face([origin + u_way * p.x + v_way * p.y + out * p.z for p in kept], shade)

    rng = part.rng
    start = low * stretch
    for r in range(rows):
        band = 1 + 0.035 * math.sin(r * 2.1)
        v0, v1 = start + r * tall, min(high * stretch, start + (r + 1.08) * tall)
        for i in range(0, cols, join):
            a, b = left + i * wide, left + min(cols, i + join) * wide
            shade = tuple(min(1, k * band) for k in part.pick(colors, 0.025))
            slip = rng.uniform(-0.02, 0.02) if r else 0.0
            with part.solid():
                put([(a, v0 + slip, 0.05), (b, v0 + slip, 0.05), (b, v1, 0.008), (a, v1, 0.008)], shade)
                put([(a, v0 + slip, -0.01), (b, v0 + slip, -0.01), (b, v0 + slip, 0.05), (a, v0 + slip, 0.05)], tuple(k * 0.8 for k in shade))
        for i in range(cols + 1):
            x = min(right - 0.07, max(left + 0.07, left + i * wide))
            shade = part.pick(covers, 0.05)
            w, h, lift = 0.09, 0.16, rng.uniform(0, 0.008)
            f, k = v0 - 0.015, v1
            with part.solid():
                put([(x - w, f, 0.045), (x, f, h + lift), (x, k, h - 0.045), (x - w, k, 0.0)], shade)
                put([(x, f, h + lift), (x + w, f, 0.045), (x + w, k, 0.0), (x, k, h - 0.045)], tuple(v * 0.93 for v in shade))
                put([(x - w, f, 0.045), (x + w, f, 0.045), (x, f, h + lift)], tuple(v * 0.78 for v in shade))
    # The boards under the tiles, and a board on each free edge.
    deck = [pitch.on(*p) for p in shape]
    part.face(deck[::-1], part.pick(g.WOOD))
    for n, (p, q) in enumerate(zip(deck, deck[1:] + deck[:1])):
        if n not in bare:
            part.beam(p + out * 0.045, q + out * 0.045, 0.07, 0.14, trim or g.DARK_WOOD, up=out)
    if tails:
        for a, b in lines(points, tails, 0.75):
            p, q = (Vector((*pitch.at, 0)) + Vector((*(pitch.along * a[0] + pitch.up * v), 0)) for v in (a[1] + 0.02, b))
            foot, head = pitch.on(p.x, p.y), pitch.on(q.x, q.y)
            part.beam(foot - out * 0.065, foot + (head - foot) * min(1, 0.9 / max(0.1, (head - foot).length)) - out * 0.065, 0.1, 0.12, g.DARK_WOOD, up=out)


def lines(points, step, margin=0.25):
    """Lines up the slope across a convex shape: ((u, low), high) for each."""
    left, right = min(p[0] for p in points) + margin, max(p[0] for p in points) - margin
    count = max(1, round((right - left) / step))
    result = []
    for k in range(count + 1):
        u = left + (right - left) * k / count
        hits = []
        for (ax, ay), (bx, by) in zip(points, points[1:] + points[:1]):
            if (ax - u) * (bx - u) <= 0 and abs(ax - bx) > 1e-6:
                hits.append(ay + (by - ay) * (u - ax) / (bx - ax))
        if len(hits) > 1 and max(hits) - min(hits) > 0.15:
            result.append(((u, min(hits)), max(hits)))
    return result


def upper(part, pitches, a, b, z, thick=0.36, color=g.MUD, inside=None, step=1.8, drop=0.02, join=min, cap=(False, False)):
    """The wall between the top z of the rooms and the roof, along a line. The roof takes it away, so the rooms stay open.

    pitches: one plane, or two. join is min for a gable and max for a valley.
    cap says which end is free. At a corner the next wall hides the end.
    """
    length = math.dist(a, b)
    way = Vector(((b[0] - a[0]) / length, (b[1] - a[1]) / length))
    pitches = pitches if isinstance(pitches, (list, tuple)) else [pitches]
    count = max(1, round(length / step))

    def top(u, v):
        x, y = a[0] + way.x * u - way.y * v, a[1] + way.y * u + way.x * v
        return join(p.z(x, y) for p in pitches) - drop

    marks = [length * k / count for k in range(count + 1)]
    if len(pitches) == 2:
        # Where the two planes meet, the wall has its highest or its lowest point.
        gaps = [top_of(p, a, way, 0) for p in pitches], [top_of(p, a, way, length) for p in pitches]
        first, last = gaps[0][0] - gaps[0][1], gaps[1][0] - gaps[1][1]
        if first * last < 0:
            marks = sorted({*marks, length * first / (first - last)})
    with part.along(a, b):
        for p, q in zip(marks, marks[1:]):
            for v, flip, tone in ((0, 1, color), (thick, -1, inside or color)):
                points = [(p, v, z), (q, v, z), (q, v, top(q, v)), (p, v, top(p, v))]
                if points[2][2] - z < 0.01 and points[3][2] - z < 0.01:
                    continue
                points = [m for n, m in enumerate(points) if n < 2 or m[2] - z > 0.004]
                part.face(points[::flip], part.pick(tone, 0.02))
        for u, flip, free in ((0, 1, cap[0]), (length, -1, cap[1])):
            if free and top(u, 0) - z > 0.02:
                part.face([(u, thick, z), (u, 0, z), (u, 0, top(u, 0)), (u, thick, max(z + 0.001, top(u, thick)))][::flip], part.pick(color, 0.02))


def top_of(pitch, a, way, u):
    return pitch.z(a[0] + way.x * u, a[1] + way.y * u)


def ridge(part, a, b, size=0.17, step=0.75, color=None):
    """Angular covers on a ridge, a hip or the high edge of a slope."""
    a, b = Vector(a), Vector(b)
    way = (b - a).normalized()
    side = way.cross(Vector((0, 0, 1))).normalized()
    top = side.cross(way)
    count = max(1, round((b - a).length / step))
    piece = (b - a) / count
    for i in range(count):
        shade = part.pick(color or g.COVERS)
        start, stop = a + piece * i - way * 0.02, a + piece * (i + 1.05)
        rings = [[end + side * s * size * k + top * t * size * k for s, t in ((-1, -0.75), (1, -0.75), (0.45, 0.55), (-0.45, 0.55))] for end, k in ((start, 1.06), (stop, 0.94))]
        part.loft([ring[::-1] for ring in rings], lambda *_, shade=shade: shade, smooth=False, bottom=True)


def valley(part, a, b, color=None):
    """The gutter of clay where two slopes meet."""
    part.beam(a, b, 0.24, 0.06, color or g.COVERS[2])


def gable(part, x0, y0, x1, y1, z, rise, eave=0.4, side=0.3, wall=g.MUD, tile=(0.66, 0.95), thick=0.36, colors=None, covers=None, trim=None, tails=1.1, join=2, inside=None):
    """Two low slopes with the ridge along x. The end walls belong to the roof."""
    middle = (y0 + y1) / 2
    pitch = rise / (middle - y0)
    front, back = Pitch((x0, y0), 90, pitch, z), Pitch((x1, y1), -90, pitch, z)
    a, b = x0 - side, x1 + side
    slope(part, front, [(a, y0 - eave), (b, y0 - eave), (b, middle), (a, middle)], tile, colors, covers, trim, (2,), tails, join)
    slope(part, back, [(b, y1 + eave), (a, y1 + eave), (a, middle), (b, middle)], tile, colors, covers, trim, (2,), tails, join)
    top = z + rise + SLAB + 0.1
    ridge(part, (a - 0.03, middle, top), (b + 0.03, middle, top), color=covers)
    if wall:
        for p, q in (((x1, y0), (x1, y1)), ((x0, y1), (x0, y0))):
            upper(part, [front, back], p, q, z, thick, wall, inside)
    return front, back


def pent(part, x0, y0, x1, y1, z, pitch, eave=0.35, side=0.22, sides=(True, True, True), wall=g.MUD, tile=(0.66, 0.95), thick=0.36, tails=1.1, colors=None, back=0.22):
    """One slope that falls to the front (-y), with its high edge over the back wall.

    sides says which walls the roof closes: left, right and back. Returns the plane and the shape, for the building site.
    """
    plane = Pitch((x0, y0), 90, pitch, z + 0.05)
    shape = [(x0 - side, y0 - eave), (x1 + side, y0 - eave), (x1 + side, y1 + back), (x0 - side, y1 + back)]
    slope(part, plane, shape, tile, colors, tails=tails)
    ridge(part, plane.on(x0 - side, y1 + back, SLAB + 0.06), plane.on(x1 + side, y1 + back, SLAB + 0.06), 0.14, 0.9)
    for wanted, a, b in zip(sides, ((x0, y1), (x1, y0), (x1, y1)), ((x0, y0), (x1, y1), (x0, y1))):
        if wanted:
            upper(part, plane, a, b, z, thick, wall)
    return plane, shape


def leaf(part, x, y, z, size=0.3, turn=0.0, color=g.CREAM, back=g.BAND, fine=True):
    """A painted leaf of clay (antefix) that ends a row of covers on a public building."""
    with part.placed(x, y, z, turn=turn):
        shape = [(-0.42, 0), (0.42, 0), (0.5, 0.4), (0.3, 0.8), (0, 1.0), (-0.3, 0.8), (-0.5, 0.4)] if fine else [(-0.42, 0), (0.42, 0), (0.48, 0.5), (0, 1.0), (-0.48, 0.5)]
        with part.solid():
            rings = [[(px * size, 0.05, pz * size) for px, pz in shape], [(px * size, -0.03, pz * size) for px, pz in shape]]
            part.loft([r[::-1] for r in rings][::-1], lambda *_: back, smooth=False, bottom=True)
        part.face([(px * size * 0.62, -0.042, (0.1 + pz * 0.72) * size) for px, pz in shape], part.pick(color, 0.02))
