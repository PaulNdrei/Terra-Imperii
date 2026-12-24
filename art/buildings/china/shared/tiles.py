"""Gray tiled roofs with straight slopes. Round tiles run from the ridge to the eave, and each row ends in a round disc.

The ridge is thick, and its ends rise a little. No corner curls up: that form comes centuries later.
"""

import math

from mathutils import Vector

from kit.roofs import _clip

from . import palette as p
from .shapes import prism

SLAB = 0.1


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
        d = Vector((x, y)) - self.at
        return d.dot(self.along), d.dot(self.up)

    @property
    def out(self):
        return Vector((-self.up.x * self.rise, -self.up.y * self.rise, 1)).normalized()


class Slope:
    """A convex shape on a plane: its corners in the plan, turning left. The first edge is the eave."""

    def __init__(self, pitch, shape):
        self.pitch, self.shape = pitch, shape
        self.points = [pitch.flat(*q) for q in shape]
        self.stretch = math.hypot(1, pitch.rise)
        self.edges = []
        for (ax, ay), (bx, by) in zip(self.points, self.points[1:] + self.points[:1]):
            nx, ny = -(by - ay), bx - ax
            size = math.hypot(nx, ny)
            self.edges.append((nx / size, ny / size / self.stretch, -(nx * ax + ny * ay) / size))
        self.left, self.right = min(q[0] for q in self.points), max(q[0] for q in self.points)
        self.low, self.high = (f(q[1] for q in self.points) * self.stretch for f in (min, max))
        self.u, self.v = Vector((*pitch.along, 0)), Vector((*pitch.up, pitch.rise)).normalized()
        self.out = self.u.cross(self.v)
        self.origin = Vector((*pitch.at, pitch.low)) + self.out * SLAB

    def put(self, part, points, shade, lean=None):
        """A face in the frame of the slope, cut at its edges. lean holds the normals for a soft round look."""
        points = [Vector(q) for q in points]
        flat = (points[1] - points[0]).cross(points[2] - points[0])
        kept, normals = _clip(points, lean or [flat] * len(points), self.edges)
        if len(kept) > 2:
            turned = [self.u * n.x + self.v * n.y + self.out * n.z for n in normals] if lean else None
            part.face([self.origin + self.u * q.x + self.v * q.y + self.out * q.z for q in kept], shade, turned)


def cover(part, on, col=0.46, row=1.05, colors=None, pans=None, discs=True, fine=True):
    """The tiles. The hollow ones between the round ones are dark, so the lines of the roof show from far."""
    colors, pans, rng = colors or p.TILES, pans or p.PANS, part.rng
    cols, rows = max(2, round((on.right - on.left) / col)), max(1, round((on.high - on.low) / row))
    wide, tall = (on.right - on.left) / cols, (on.high - on.low) / rows
    arc = [(-1.0, 0.0), (-0.5, 0.86), (0.5, 0.86), (1.0, 0.0)] if fine else [(-1.0, 0.0), (0.0, 1.0), (1.0, 0.0)]
    lean = [Vector((s, 0, t + 0.35)).normalized() for s, t in arc]
    for r in range(rows):
        v0, v1 = on.low + r * tall, min(on.high, on.low + (r + 1.06) * tall)
        for i in range(0, cols, 2):
            a, b = on.left + i * wide, on.left + min(cols, i + 2) * wide
            shade, slip = part.pick(pans, 0.04), rng.uniform(-0.015, 0.015) if r else 0.0
            with part.solid():
                on.put(part, [(a, v0 + slip, 0.045), (b, v0 + slip, 0.045), (b, v1, 0.006), (a, v1, 0.006)], shade)
                on.put(part, [(a, v0 + slip, -0.02), (b, v0 + slip, -0.02), (b, v0 + slip, 0.045), (a, v0 + slip, 0.045)], tuple(k * 0.85 for k in shade))
        for i in range(cols + 1):
            x = min(on.right - 0.11, max(on.left + 0.11, on.left + i * wide))
            shade, size, high = part.pick(colors, 0.05), 0.105, 0.13 + rng.uniform(0, 0.008)
            f = v0 - (0.05 if r == 0 else 0.015)
            front = [(x + s * size, f, 0.03 + t * high) for s, t in arc]
            back = [(x + s * size * 0.9, v1, t * high * 0.88) for s, t in arc]
            with part.solid():
                for j in range(len(arc) - 1):
                    on.put(part, [front[j], front[j + 1], back[j + 1], back[j]], shade, [lean[j], lean[j + 1], lean[j + 1], lean[j]])
                if r or not discs:
                    on.put(part, front[::-1], tuple(k * 0.75 for k in shade))
    if discs:
        for i in range(cols + 1):
            x = min(on.right - 0.11, max(on.left + 0.11, on.left + i * wide))
            place = on.origin + on.u * x + on.v * (on.low - 0.055) + on.out * 0.07
            down = Vector((-on.pitch.up.x, -on.pitch.up.y, 0))
            sides = 7 if fine else 6
            ring = [place + (on.u * math.cos(k * math.tau / sides) + Vector((0, 0, 1)) * math.sin(k * math.tau / sides)) * 0.108 for k in range(sides)]
            if (ring[1] - ring[0]).cross(ring[2] - ring[0]).dot(down) < 0:
                ring = ring[::-1]
            with part.solid():
                part.face(ring, part.pick(p.DISC, 0.05))
                if fine:
                    part.face([place + (q - place) * 0.45 + down * 0.012 for q in ring[::2]], tuple(v * 0.7 for v in p.DISC))


def deck(part, on, tails=0.62, trim=None, bare=(), wood=None):
    """Boards under the tiles, the round ends of the rafters under the eave, and a board on each free edge."""
    points = [on.pitch.on(*q) for q in on.shape]
    part.face(points[::-1], part.pick(p.WOOD))
    out = on.pitch.out
    for n, (a, b) in enumerate(zip(points, points[1:] + points[:1])):
        if n not in bare:
            part.beam(a + out * 0.045, b + out * 0.045, 0.08, 0.15 if n == 0 else 0.26, trim or p.DARK_WOOD, up=out)
    if tails:
        for (u, low), high in lines(on.points, tails, 0.3):
            if high - low < 0.5:
                continue
            q = Vector((*on.pitch.at, 0)) + Vector((*(on.pitch.along * u + on.pitch.up * (low + 0.05)), 0))
            foot = on.pitch.on(q.x, q.y) - out * 0.06
            part.beam(foot, foot + on.v * min(1.15, (high - low) * 0.9), 0.1, 0.1, wood or p.PALE_WOOD, up=out)


def lines(points, step, margin=0.25):
    """Lines up the slope across a convex shape: ((u, low), high) for each."""
    left, right = min(q[0] for q in points) + margin, max(q[0] for q in points) - margin
    count = max(1, round((right - left) / step))
    result = []
    for k in range(count + 1):
        u = left + (right - left) * k / count
        hits = [ay + (by - ay) * (u - ax) / (bx - ax) for (ax, ay), (bx, by) in zip(points, points[1:] + points[:1]) if (ax - u) * (bx - u) <= 0 and abs(ax - bx) > 1e-6]
        if len(hits) > 1 and max(hits) - min(hits) > 0.15:
            result.append(((u, min(hits)), max(hits)))
    return result


def ridge(part, a, b, size=0.2, tall=0.3, ends=True):
    """A thick ridge of stacked tiles. Its two ends rise, and discs close them."""
    a, b = Vector(a), Vector(b)
    way = (b - a).normalized()
    count = max(1, round((b - a).length / 1.1))
    up, k = tall / 2, tall / 0.3
    for i in range(count):
        q, r = a + (b - a) * (i / count), a + (b - a) * ((i + 1) / count)
        part.beam(q, r, size, tall, p.RIDGE, ends=False)
        part.beam(q + Vector((0, 0, up + 0.03)), r + Vector((0, 0, up + 0.03)), size * 1.35, 0.07, p.TILES, ends=False)
    turn = math.degrees(math.atan2(way.y, way.x))
    for q, side in ((a, -1), (b, 1)):
        with part.placed(q.x, q.y, q.z, turn=turn):
            if not ends:
                part.box(side * 0.02, 0, -up - 0.02, 0.1, size * 1.45, tall + 0.1, p.RIDGE, bevel=0.0, bottom=True)
                continue
            # The end grows to the outside like a fin.
            fin = [(-0.55 * k, -up), (0.14, -up), (0.14, up + 0.24 * k), (0.02, up + 0.25 * k), (-0.16 * k, up + 0.12 * k), (-0.55 * k, up + 0.068)]
            prism(part, [(x * side, z) for x, z in fin][::side], -size * 0.62, size * 0.62, p.RIDGE)
            with part.placed(side * 0.155, 0, 0.0, turn=90 * side):
                for z in (-0.03 * k, 0.17 * k):
                    part.face([(math.cos(n * math.tau / 7) * 0.09 * k, 0, z + math.sin(n * math.tau / 7) * 0.09 * k) for n in range(7)], p.DISC)


def hip(part, a, b, size=0.17, tall=0.2):
    """The ridge on a corner, from the eave up. Its low end has a short raised block."""
    a, b = Vector(a), Vector(b)
    way = (b - a).normalized()
    top = way.cross(Vector((0, 0, 1))).normalized().cross(way)
    part.beam(a, b, size, tall, p.RIDGE, up=top)
    part.beam(a + top * (tall / 2 + 0.025), b + top * (tall / 2 + 0.025), size * 1.35, 0.06, p.TILES, up=top)
    part.beam(a - way * 0.04 + top * 0.06, a + way * 0.34 + top * 0.12, size * 1.2, tall + 0.14, p.RIDGE, up=top)


def upper(part, pitches, a, b, z, thick=0.28, color=p.LIME, inside=None, step=1.6, drop=0.02, posts=True, wood=None, tie=False):
    """The wall between the top z of the rooms and the roof, along a line. The roof takes it away, so the rooms stay open."""
    length = math.dist(a, b)
    way = Vector(((b[0] - a[0]) / length, (b[1] - a[1]) / length))
    count = max(2, 2 * round(length / step / 2))

    def top(u, v=0.0):
        x, y = a[0] + way.x * u - way.y * v, a[1] + way.y * u + way.x * v
        return min(q.z(x, y) for q in pitches) - drop

    marks = [length * k / count for k in range(count + 1)]
    with part.along(a, b):
        for m, q in zip(marks, marks[1:]):
            for v, flip, tone in ((0, 1, color), (thick, -1, inside or color)):
                points = [(m, v, z), (q, v, z), (q, v, top(q, v)), (m, v, top(m, v))]
                points = [k for n, k in enumerate(points) if n < 2 or k[2] - z > 0.004]
                if len(points) > 2:
                    part.face(points[::flip], part.pick(tone, 0.02))
        if posts:
            # The frame shows on the gable: a short beam in the middle, and posts that carry it and the ridge.
            wood, high = wood or p.WOOD, top(length / 2) - z
            half, steep = high * 0.48, high / (length / 2)
            u = (half + 0.24) / steep  # here the roof is just over the beam
            if tie:
                part.box(length / 2, 0.02, z - 0.2, length, 0.13, 0.18, wood, bevel=0.0, bottom=True)
            part.box(length / 2, 0.02, z + half, length - u * 2, 0.12, 0.17, wood, bevel=0.0, bottom=True)
            part.box(length / 2, 0.03, z + half + 0.12, 0.17, 0.1, high - half - 0.3, wood, bevel=0.0)
            for v in (u + 0.2, length - u - 0.2):
                part.box(v, 0.03, z - 0.02, 0.17, 0.1, half + 0.04, wood, bevel=0.0)


def gable(part, x0, y0, x1, y1, z, rise, eave=0.8, side=0.65, wall=p.LIME, thick=0.28, colors=None, pans=None, fine=True, col=0.46, row=1.05, discs=True, trim=None, tails=0.62, posts=True, ends=(True, True), crest=0.3, wood=None):
    """Two slopes with the ridge along x. The end walls belong to the roof. Returns the two slopes for the site."""
    middle = (y0 + y1) / 2
    pitch = rise / (middle - y0)
    a, b = x0 - side, x1 + side
    front, back = Pitch((x0, y0), 90, pitch, z), Pitch((x1, y1), -90, pitch, z)
    slopes = [Slope(front, [(a, y0 - eave), (b, y0 - eave), (b, middle), (a, middle)]), Slope(back, [(b, y1 + eave), (a, y1 + eave), (a, middle), (b, middle)])]
    for one in slopes:
        cover(part, one, col, row, colors, pans, discs, fine)
        deck(part, one, tails, trim, bare=(2,))
    top = z + rise + SLAB + 0.01 + crest / 2
    ridge(part, (a - 0.04, middle, top), (b + 0.04, middle, top), crest * 0.67, crest)
    for wanted, m, q in zip(ends, ((x0, y1), (x1, y0)), ((x0, y0), (x1, y1))):
        if wanted and wall:
            upper(part, [front, back], m, q, z, thick, wall, posts=posts, wood=wood)
    return slopes


def hipped(part, x0, y0, x1, y1, z, rise, eave=0.8, fine=True, col=0.46, row=1.05, discs=True, trim=None, tails=0.62, draw=True, cap=True):
    """Four slopes. The ridge follows x. A square plan ends in a point."""
    half, middle = (y1 - y0) / 2, (y0 + y1) / 2
    pitch = rise / half
    a, b, f, k = x0 - eave, x1 + eave, y0 - eave, y1 + eave
    run = half + eave
    p1, p2 = (a + run, middle), (b - run, middle)
    point = p2[0] - p1[0] < 0.05
    slopes = [
        Slope(Pitch((x0, y0), 90, pitch, z), [(a, f), (b, f), p2] + ([] if point else [p1])),
        Slope(Pitch((x1, y0), 180, pitch, z), [(b, f), (b, k), p2]),
        Slope(Pitch((x1, y1), -90, pitch, z), [(b, k), (a, k), p1] + ([] if point else [p2])),
        Slope(Pitch((x0, y1), 0, pitch, z), [(a, k), (a, f), p1]),
    ]
    if not draw:
        return slopes
    low, top = z - eave * pitch + SLAB + 0.1, z + rise + SLAB + 0.1
    for one in slopes:
        cover(part, one, col, row, None, None, discs, fine)
        deck(part, one, tails, trim, bare=(1, 2, 3))
    for q, r in (((a, f), p1), ((b, f), p2), ((b, k), p2), ((a, k), p1)):
        hip(part, (*q, low), (*r, top))
    if point and cap:
        part.lathe(p1[0], middle, top - 0.05, [(0.24, 0), (0.26, 0.14), (0.12, 0.2), (0.17, 0.34), (0.03, 0.52)], p.RIDGE, sides=7, smooth=False)
    elif not point:
        ridge(part, (p1[0] - 0.25, middle, top + 0.08), (p2[0] + 0.25, middle, top + 0.08))
    return slopes


def pent(part, x0, y0, x1, y1, z, pitch, eave=0.6, side=0.4, back=0.2, **style):
    """One slope that falls to the front. z is its height over the front line."""
    plane = Pitch((x0, y0), 90, pitch, z)
    one = Slope(plane, [(x0 - side, y0 - eave), (x1 + side, y0 - eave), (x1 + side, y1 + back), (x0 - side, y1 + back)])
    trim, tails = style.pop("trim", None), style.pop("tails", 0.62)
    cover(part, one, **style)
    deck(part, one, tails, trim)
    return one


def lantern(part, x, y, z, w=1.7, d=0.95, h=0.55, rise=0.42):
    """A small raised roof on the ridge. Air, heat and steam leave through the bars under it. z is the top of the ridge."""
    with part.placed(x, y, z):
        part.box(0, 0, -0.75, w, d, 0.75 + h, p.DARK_WOOD, bevel=0.0)
        for side in (-1, 1):
            for k in range(6):
                part.box(-w / 2 + 0.14 + (w - 0.28) * k / 5, side * d / 2, 0.02, 0.07, 0.07, h - 0.02, p.RED, bevel=0.0)
            for level in (0.0, h - 0.08):
                part.box(0, side * d / 2, level, w + 0.1, 0.12, 0.09, p.RED, bevel=0.0, bottom=True)
        gable(part, -w / 2, -d / 2, w / 2, d / 2, h, rise, eave=0.32, side=0.26, wall=p.LIME, fine=False, col=0.4, row=0.9, tails=0, posts=False, thick=0.1, crest=0.17)
