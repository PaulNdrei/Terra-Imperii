"""The body of an animal with four legs, from its `Measures`: trunk, neck, head, legs and hooves.

The numbers are those of the doe in `measures.py`. A `Coat` gives the colors.
"""

import numpy as np

from kit.mesh import EYE, FIXED, SKIN, Skin, ellipse, rgb
from kit.shade import bake

from .shell import fine_skin, reduced
from .surface import Body, Tube, melt, smooth, unit

# From the rump to the breast: y, z, half width, over the axis, under it.
TRUNK = [
    (0.575, 0.850, 0.045, 0.060, 0.090),
    (0.535, 0.840, 0.094, 0.128, 0.150),
    (0.430, 0.825, 0.126, 0.175, 0.190),
    (0.290, 0.820, 0.130, 0.180, 0.190),
    (0.110, 0.800, 0.138, 0.176, 0.250),
    (-0.070, 0.785, 0.143, 0.184, 0.275),
    (-0.240, 0.775, 0.136, 0.212, 0.268),
    (-0.385, 0.785, 0.112, 0.212, 0.225),
    (-0.485, 0.775, 0.086, 0.140, 0.150),
    (-0.545, 0.760, 0.045, 0.060, 0.070),
]
# y and z from the bone `Neck`, half width, to the back, to the throat.
NECK = [
    (0.090, 0.010, 0.112, 0.125, 0.170),
    (-0.030, 0.085, 0.090, 0.112, 0.145),
    (-0.145, 0.240, 0.067, 0.078, 0.100),
    (-0.232, 0.382, 0.057, 0.062, 0.076),
    (-0.264, 0.440, 0.050, 0.034, 0.060),
]
# Along the head, from the back of the skull to the nose, as shares of its length: place, half width, over, under.
HEAD = [
    (-0.13, 0.085, 0.080, 0.080),
    (0.00, 0.165, 0.150, 0.170),
    (0.16, 0.196, 0.178, 0.225),
    (0.32, 0.190, 0.170, 0.225),
    (0.47, 0.156, 0.138, 0.185),
    (0.63, 0.126, 0.110, 0.142),
    (0.79, 0.115, 0.098, 0.124),
    (0.92, 0.120, 0.098, 0.118),
    (1.00, 0.086, 0.064, 0.080),
]
HEAD_LONG, HEAD_WAY = 0.372, unit(np.array((0.0, -0.86, -0.51)))
# x, y, z, half width, to the front, to the back.
FRONT = [
    (0.080, -0.330, 0.680, 0.055, 0.085, 0.085),
    (0.092, -0.268, 0.575, 0.045, 0.062, 0.062),
    (0.086, -0.276, 0.450, 0.032, 0.040, 0.040),
    (0.080, -0.285, 0.330, 0.028, 0.034, 0.030),
    (0.078, -0.285, 0.265, 0.020, 0.024, 0.024),
    (0.077, -0.284, 0.170, 0.0175, 0.021, 0.022),
    (0.076, -0.284, 0.090, 0.0225, 0.025, 0.029),
    (0.076, -0.300, 0.050, 0.0185, 0.022, 0.022),
    (0.076, -0.312, 0.030, 0.0215, 0.027, 0.026),
]
HIND = [
    (0.080, 0.390, 0.700, 0.060, 0.150, 0.130),
    (0.098, 0.330, 0.590, 0.052, 0.112, 0.125),
    (0.096, 0.378, 0.480, 0.035, 0.066, 0.062),
    (0.086, 0.440, 0.408, 0.0245, 0.037, 0.040),
    (0.080, 0.476, 0.360, 0.0255, 0.032, 0.044),
    (0.079, 0.474, 0.290, 0.0195, 0.026, 0.028),
    (0.079, 0.462, 0.180, 0.0175, 0.022, 0.023),
    (0.078, 0.452, 0.090, 0.0225, 0.026, 0.030),
    (0.078, 0.434, 0.050, 0.0185, 0.022, 0.022),
    (0.078, 0.422, 0.030, 0.0215, 0.027, 0.026),
]
SHOULDER = [(0.054, -0.350, 0.925, 0.045, 0.060, 0.075), (0.082, -0.425, 0.740, 0.066, 0.092, 0.115), (0.087, -0.320, 0.600, 0.056, 0.078, 0.080)]
THIGH = [(0.062, 0.430, 0.870, 0.062, 0.120, 0.090), (0.084, 0.390, 0.730, 0.072, 0.160, 0.145), (0.096, 0.335, 0.600, 0.056, 0.115, 0.128)]
AHEAD = (0, -1, 0)
# The rings of a leg at each level. Each joint keeps a ring on both sides, so that it bends softly.
LEG_ROWS = {
    "F": ([1.35, 1.65, 2, 2.6, 3, 3.4, 4, 5, 5.6, 6, 6.4, 7, 8], [1.4, 2, 3, 4, 5.6, 6, 7, 8], [1.3, 3, 6, 8], [1.2, 3, 8]),
    "H": ([1.75, 2, 2.5, 3, 3.6, 4, 4.4, 5, 6, 6.6, 7, 7.4, 8, 9], [1.75, 2.4, 3, 4, 5, 6.6, 7, 8, 9], [1.6, 2.6, 4, 7, 9], [1.5, 4, 9]),
}
INK, HOOF = rgb("2B1F1B"), rgb("3A2C26")
CHAINS = {"F": ("FShoulder", "FUpper", "FLower", "FCannon", "FToe"), "H": ("HUpper", "HLower", "HCannon", "HToe")}

_known = {}


class Beast:
    """Makes one level of one animal. `paint(p, normal, beast)` gives the color of the coat at some points."""

    def __init__(self, measures, paint, level, foot=None):
        """`foot(beast, leg)` draws a foot. Without it, the animal has two toes of horn."""
        self.m, self.paint, self.level, self.foot = measures, paint, level, foot or hoof
        self.tall = measures.height
        self.bones = measures.bones()
        self.rest = {name: at for name, (_, at) in self.bones.items()}
        self.skin = Skin(level)
        self.colors = {}
        self._tubes()

    def form(self, name):
        """A table of this file, or the one that the animal has in its place."""
        return self.m.forms.get(name, globals()[name])

    # --- the clay --------------------------------------------------------------------------------

    def _tubes(self):
        m, h = self.m, self.tall
        self.body = Body(0.055 * h)
        self.trunk = self.body.add(Tube([
            (m.place((0, y, z)), w * m.width * h, up * h * self._high, low * h * self._high * m.depth) for y, z, w, up, low in self.form("TRUNK")
        ], cap=0.3))  # fmt: skip
        base, n, t = self.rest["Neck"], m.neck * h, m.neck_thick * h
        hair = [m.throat * h * v for v in (0.5, 1.0, 1.0, 0.55, 0.0)]
        self.neck = self.body.add(Tube([
            (base + (0, y * n, z * n), w * t, up * t, low * t + more) for (y, z, w, up, low), more in zip(self.form("NECK"), hair)
        ], up=(0, 1, 0.6)))  # fmt: skip
        long = HEAD_LONG * m.head * h
        self.nose = self.rest["Head"] + HEAD_WAY * long
        self.head = self.body.add(Tube([
            (self.rest["Head"] + HEAD_WAY * s * long, w * long, up * long, low * long * (m.muzzle if s > 0.5 else 1)) for s, w, up, low in self.form("HEAD")
        ]), 0.03 * h)  # fmt: skip
        self.head_long = long
        self.legs = {}
        for end, rows, muscle in (("F", self.form("FRONT"), self.form("SHOULDER")), ("H", self.form("HIND"), self.form("THIGH"))):
            for side, sign in (("L", 1), ("R", -1)):
                big = m.haunch if end == "H" else 1.0
                self.body.add(self._limb(muscle, sign, [big] * len(muscle)))
                self.legs[end + side] = self.body.add(self._limb(rows, sign, [big] + [m.bone] * (len(rows) - 1)), 0.035 * h)

    @property
    def _high(self):
        """The trunk is lower when the legs are longer."""
        return (1 - 0.57 * self.m.legs) / 0.43

    def _limb(self, rows, sign, thick):
        """`thick` changes the size of each row."""
        return Tube([
            (self.m.place((x * sign, y, z)), *(v * t * self.tall for v in sizes)) for (x, y, z, *sizes), t in zip(rows, thick)
        ], up=AHEAD, cap=0.6, across=(0, 0, -1))  # fmt: skip

    # --- the bones of a point --------------------------------------------------------------------

    def _chain(self, points, names, end, soft):
        """The bones of a chain, from the nearest place on it."""
        line = np.array([self.rest[name] for name in names] + [end])
        way = line[1:] - line[:-1]
        t = np.clip(((points[:, None] - line[:-1]) * way).sum(2) / (way * way).sum(1), 0, 1)
        best = np.argmin(np.linalg.norm(points[:, None] - line[:-1] - t[..., None] * way, axis=2), axis=1)
        long = np.linalg.norm(way, axis=1)
        start = np.concatenate(((0,), np.cumsum(long)))
        gone = start[best] + t[np.arange(len(points)), best] * long[best]
        after = [np.ones(len(points))] + [smooth(s - k, s + k, gone) for s, k in zip(start[1:-1], np.broadcast_to(soft, len(names) - 1))]
        after.append(np.zeros(len(points)))
        return {name: after[i] * (1 - after[i + 1]) if i + 1 < len(names) else after[i] for i, name in enumerate(names)}

    def weights(self, points, head=False):
        """The bones of some points. Where a leg leaves the trunk, both pull, and more of the leg farther out."""
        points = np.asarray(points, float)
        h = self.tall
        if head:
            t = smooth(-0.10, 0.10, ((points - self.rest["Head"]) @ HEAD_WAY) / self.head_long)
            total = {"Head": t, "NeckTop": 1 - t}
        else:
            total = self._chain(points, ("Hips", "Loin", "Spine", "Chest", "Neck", "NeckTop", "Head"), self.nose, np.array((0.08, 0.08, 0.08, 0.10, 0.10, 0.05)) * h)
            inner = melt(self.trunk.distance(points), self.neck.distance(points), 0.05 * h)
            for leg, tube in self.legs.items():
                end, side = leg
                same = points[:, 0] * (1 if side == "L" else -1) > 0
                share = smooth(0.035 * h, 0.0, tube.distance(points)) * smooth(-0.045 * h, 0.030 * h, inner) * same
                names = [name + side for name in CHAINS[end]]
                foot = self.rest[end + "Toe" + side] * (1, 1, 0) + (0, -0.03 * h, 0)
                own = self._chain(points, names, foot, 0.028 * h)
                total = {name: w * (1 - share) for name, w in total.items()} | {name: w * share for name, w in own.items()}
        return [{name: float(w[i]) for name, w in total.items()} for i in range(len(points))]

    # --- the mesh --------------------------------------------------------------------------------

    def loft(self, tube, rows, sides, head=False, start=0.0, far=1.35, ends=(False, False), buried=False):
        first = len(self.skin.points)
        rings = [self.body.skin(tube, row, sides, start, far) for row in rows]
        if buried:
            # The open end goes on inside the shell, so nobody sees its edge.
            middle = np.mean(rings[0], axis=0)
            rings.insert(0, [middle + (p - middle) * 0.6 for p in rings[0]])
        flat = np.array([p for ring in rings for p in ring])
        known = {tuple(p): w for p, w in zip(flat, self.weights(flat, head))}
        own = lambda p, _=None: known[tuple(p)]  # noqa: E731
        self.skin.loft(rings, own, SKIN, start=ends[0], end=ends[1], flip=self._turned(rings))
        self._finish(first)

    @staticmethod
    def _turned(rings):
        """True when the ring goes the other way around the axis, so that the faces look out."""
        # A ring in the middle tells it, because the ones at the ends can lie inside the body.
        i = len(rings) // 2
        a, b = np.array(rings[i - 1]), np.array(rings[i])
        out = np.cross(np.roll(a, -1, axis=0) - a, b.mean(0) - a.mean(0))
        return float((out * (a - a.mean(0))).sum()) < 0

    def _shell(self, triangles):
        """The trunk, the neck and the upper legs in one piece. The rings of the head and the lower legs begin in it."""
        h, m, poll = self.tall, self.m, self.rest["Head"]
        cut = {"F": m.place((0, 0, 0.500))[2], "H": m.place((0, 0, 0.470))[2]}
        joints = np.array([self.rest[name + "L"] for name in ("FLower", "HLower")] + [self.rest[n] for n in ("Neck", "NeckTop", "Head")])

        def keep(p):
            leg = np.where(p[:, 1] < 0.05 * h, cut["F"], cut["H"])
            return (p[:, 2] > leg) & (((p - poll) @ HEAD_WAY < 0.36 * self.head_long) | (self.head.distance(p) > 0.004 * h))

        def dense(p):
            near = np.abs(p) * (1, 0, 0) + p * (0, 1, 1)
            bends = smooth(0.20 * h, 0.05 * h, np.linalg.norm(near[:, None] - joints, axis=2).min(1)) * 0.6
            # The light place around the tail needs a clear edge.
            return np.maximum(bends, smooth(0.24 * h, 0.12 * h, np.linalg.norm(p - self.rest["Tail4"], axis=1)) * 0.8)

        low, high = m.place((-0.26, -1.15, 0.36)), m.place((0.26, 0.72, 1.0)) + (0, 0, 0.62 * m.neck * h)
        # The fine skin takes some seconds, and it is the same for each level.
        if id(m) not in _known:
            _known[id(m)] = fine_skin(self.body, low, high, h / 95, keep)
        points, faces = reduced(self.body, *_known[id(m)], triangles, dense)
        first = len(self.skin.points)
        for point, bones in zip(points, self.weights(points)):
            self.skin._add(point, bones, np.array((0, 0, 1.0)))
        for face in faces:
            self.skin._face([first + i for i in face], SKIN, (1.0, 1.0, 1.0))
        self._finish(first)

    def _finish(self, first):
        """Takes the light and the color from the whole body, so that no edge shows between two parts."""
        points = np.array(self.skin.points[first:])
        normals = self.body.normal(points)
        colors = self.paint(points, normals, self)
        for i, (normal, color) in enumerate(zip(normals, colors)):
            self.skin.normals[first + i] = normal
            self.colors[first + i] = color

    def make(self):
        choose = self.skin.by_level
        self._shell(choose(1700, 620, 220, 90))
        heads = choose([0, 0.4, 1, 1.5, 2, 2.5, 3, 3.5, 4, 4.5, 5, 5.5, 6, 6.5, 7, 7.4, 7.75, 8], [0, 1, 2, 3, 4, 5.5, 7, 8], [0, 1.5, 3, 5, 8], [0, 2, 8])
        self.loft(self.head, heads, choose(16, 8, 6, 4), head=True, far=1.25, ends=(True, True))
        for leg, tube in self.legs.items():
            fine, *others = LEG_ROWS[leg[0]]
            rows = choose(fine, *others)
            self.loft(tube, rows, choose(9, 6, 4, 3), far=1.35, buried=True)
            self.foot(self, leg)
        return self

    # --- small parts -----------------------------------------------------------------------------

    def on_head(self, along, angle, out=0.0):
        """A point on the skin of the head and its normal. `along` goes from 0 (poll) to 1 (nose), 0 degrees is the chin."""
        row = float(np.interp(along, [r[0] for r in self.form("HEAD")], range(len(self.form("HEAD")))))
        middle, way = self.head.ring(row, 1, np.radians(angle))
        steps = np.linspace(0.5, 1.6, 45)
        field = self.body.distance(middle + way * steps[:, None])
        point = middle + way[0] * steps[int(np.argmax(field > 0))]
        normal = self.body.normal(point[None])[0]
        return point + normal * out, normal

    def eyes(self, along=0.345, angle=113, size=0.080, lid=rgb("4E3527")):
        """Large, dark and like an almond, with an upper lid and one small light."""
        if self.level > 1:
            return
        head = lambda *_: {"Head": 1.0}  # noqa: E731
        size *= self.head_long
        for sign in (1, -1):
            point, normal = self.on_head(along, angle * sign)
            # The eye looks a little to the front, so its front corner lies deeper.
            ahead = unit(HEAD_WAY - normal * np.dot(HEAD_WAY, normal))
            over = np.cross(ahead, normal)
            over *= np.sign(over[2])

            def spot(a, wide, high, out, dx=0.0, dz=0.0):
                c, s = np.cos(a), np.sin(a)
                high *= (1 - 0.45 * abs(c) ** 3) * (0.80 if s < 0 else 1.0)
                return point + normal * out + ahead * (dx + c * wide) + over * (dz + s * high - 0.10 * size * c)

            def leaf(wide, high, out, sides, dx=0.0, dz=0.0):
                ring = [spot(2 * np.pi * i / sides, wide, high, out, dx, dz) for i in range(sides)]
                return ring if np.dot(np.cross(ring[1] - ring[0], ring[2] - ring[1]), normal) > 0 else ring[::-1]

            sides = self.skin.by_level(12, 6)
            rim = [leaf(size * a, size * b, size * o, sides) for a, b, o in ((1.45, 1.05, -0.40), (1.14, 0.86, 0.04))]
            self.skin.loft(rim, head, FIXED, lid, end=True)
            ball = [leaf(size * a, size * a * 0.76, size * o, sides) for a, o in ((1.0, 0.00), (0.86, 0.17), (0.50, 0.27))]
            self.skin.loft(ball, head, EYE, INK, end=True)
            if self.level > 0:
                continue
            self.skin.patch(leaf(size * 0.21, size * 0.21, size * 0.33, 5, size * 0.24, size * 0.30), head, EYE, (1.0, 0.99, 0.96))
            # The lid is a small roof over the eye.
            turns = np.radians(np.linspace(8, 172, 8))
            roof = [[spot(a, size * w, size * h, size * o) for a in turns] for w, h, o in ((1.62, 1.42, -0.42), (1.30, 1.12, 0.26), (1.04, 0.74, 0.20))]
            first = len(self.skin.points)
            out = np.cross(roof[0][1] - roof[0][0], roof[1][0] - roof[0][0])
            self.skin.loft(roof, head, SKIN, closed=False, flip=np.dot(out, normal) < 0)
            for i, c in enumerate(self.paint(np.array(self.skin.points[first:]), self.body.normal(self.skin.points[first:]), self)):
                self.colors[first + i] = c * 0.86

    def mouth(self, color=rgb("3A2823"), back=0.74, angle=58):
        """A dark line between the lips, and the two holes of the nose."""
        if self.level > 0:
            return
        head = lambda *_: {"Head": 1.0}  # noqa: E731
        long = self.head_long
        for sign in (1, -1):
            line = [self.on_head(a, (angle + b) * sign, 0.0012) for a, b in zip(np.linspace(back, 0.975, 6), (10, 5, 2, 0, 0, 0))]
            half = [0.002 * long, *[0.0055 * long] * 5]
            rows = [[p + np.array((0, 0, w * k)) for (p, _), w in zip(line, half)] for k in (-1, 1)]
            out = np.cross(rows[0][1] - rows[0][0], rows[1][0] - rows[0][0])
            self.skin.loft(rows, head, FIXED, color, closed=False, flip=np.dot(out, line[0][1]) < 0)
            point, normal = self.on_head(0.975, 118 * sign, 0.0015)
            aside = unit(np.cross(normal, (0, 0, 1.0)))
            up = np.cross(aside, normal)
            hole = [point + long * (aside * np.cos(a) * 0.026 + up * np.sin(a) * 0.017) for a in np.arange(6) * np.pi / 3]
            if np.dot(np.cross(hole[1] - hole[0], hole[2] - hole[1]), normal) < 0:
                hole.reverse()
            self.skin.patch(hole, head, FIXED, rgb("120C0B"))

    def ear(self, long=0.195, wide=0.056, out=(0.84, 0.16, 0.60), inside=rgb("D9BFA2"), outside=rgb("8F6440")):
        """A leaf with a hollow. Its bone turns it."""
        long, wide = long * self.tall * self.m.ear, wide * self.tall * self.m.ear
        rows = self.skin.by_level((0, 0.10, 0.22, 0.38, 0.54, 0.70, 0.86, 1.0), (0, 0.30, 0.70, 1.0), (0, 0.45, 1.0), (0, 0.45, 1.0))
        half = self.skin.by_level(5, 3, 2, 2)  # points on each side of the leaf
        for side, sign in (("L", 1), ("R", -1)):
            base = self.rest["Ear" + side]
            way = unit(np.array(out) * (sign, 1, 1))
            face = unit(np.array((0.62 * sign, -0.90, -0.10)))
            face = unit(face - way * np.dot(face, way))
            across = np.cross(way, face)
            rings = []
            for t in rows:
                w = wide * np.interp(t, (0, 0.12, 0.38, 0.6, 0.85, 1), (0.46, 0.60, 1.0, 0.95, 0.52, 0.04))
                deep = 0.75 * w * (1 - 0.35 * t)
                middle = base + way * t * long + np.array((0, 0, 0.06 * long * np.sin(np.pi * t))) - face * long * 0.05 * t * t
                # First the back of the leaf, and then its hollow on the way home.
                spots = [(-1 + 2 * i / half, 1.0) for i in range(half + 1)] + [(1 - 2 * i / half, 0.45) for i in range(1, half)]
                rings.append([middle + across * v * w - face * deep * (1 - v * v) * share for v, share in spots])
            weigh = lambda *_, bone="Ear" + side: {bone: 1.0}  # noqa: E731
            self.skin.loft(rings, weigh, SKIN, lambda _, i: outside if i < half else inside, flip=self._turned(rings))

    def done(self):
        """Bakes the soft shadow and mixes it with the colors of the coat."""
        bake(self.skin)
        for i, color in self.colors.items():
            self.skin.light[i] = tuple(a * b for a, b in zip(self.skin.light[i], color))
        return self.skin


def hoof(beast, leg):
    """Two toes. From far away they are one."""
    tube = beast.legs[leg]
    top = tube.axis[-1]
    wide, ahead, behind = tube.sizes[-1] * 1.12
    bone = {leg[0] + "Toe" + leg[1]: 1.0}
    two = beast.level < 2
    sides = beast.skin.by_level(6, 5, 4, 3)
    for sign in (1, -1) if two else (0,):
        w = wide * (0.56 if two else 1.0)
        x = top[0] + sign * wide * 0.52
        high = ellipse(sides, w * 0.82, (ahead + behind) * 0.46, x, top[1] - 0.004 * beast.tall, top[2] + 0.006 * beast.tall, start=np.pi)
        low = ellipse(sides, w, (ahead + behind) * 0.62, x, top[1] - 0.014 * beast.tall, 0.0, start=np.pi)
        beast.skin.loft([low, high], lambda *_: bone, FIXED, HOOF, end=True)
