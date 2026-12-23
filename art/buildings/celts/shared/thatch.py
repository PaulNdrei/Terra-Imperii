"""Steep roofs of thick straw. The ridge lies along x: turn the part for another direction.

A roof is a pile of bands. Each band ends in a soft step, and the lowest one hangs over the wall. `Roof` knows the
planes, so walls, rafters and porches can ask it for a height.
"""

import math

from . import palette as p

THICK = 0.3  # the straw, across the slope
STEEP_END = 0.62  # an end slope is steeper than a long one


def _mix(a, b, t, light):
    return tuple((u + (v - u) * t) * light for u, v in zip(a, b))


class Roof:
    """form: `gable`, `hip`, `half` (a gable with a small slope on its top) or `gablet` (a hip with a small gable there)."""

    def __init__(self, x0, y0, x1, y1, z, pitch=1.2, eave=0.8, side=0.5, form="gable", share=0.6, thick=THICK):
        self.cx, self.cy, self.half = (x0 + x1) / 2, (y0 + y1) / 2, (y1 - y0) / 2
        self.pitch, self.form, self.z = pitch, form, z
        self.run = self.half + eave
        self.x = (x1 - x0) / 2 + side
        self.deep = thick * math.sqrt(1 + pitch * pitch)  # the straw, straight up
        self.top = z + 0.03 + pitch * self.half + self.deep
        self.low = self.top - pitch * self.run
        self.count = max(3, round(math.hypot(self.run, self.top - self.low) / 0.62))
        self.share = round(share * self.count) / self.count

    def length(self, t):
        """Half of the length at t, from 0 at the eave to 1 at the ridge."""
        k, s = self.run * STEEP_END, self.share
        if self.form == "hip":
            return self.x - k * t
        if self.form == "half":
            # The low corners draw back to the wall in a curve. Straight ones end in thin blades.
            return self.x - k * max(0.0, t - s) - 0.45 * max(0.0, 1 - t / 0.4) ** 2
        if self.form == "gablet":
            return self.x - k * min(t, s)
        return self.x

    def under(self, y):
        """The height of the lower side of the straw."""
        return self.top - self.deep - self.pitch * abs(y - self.cy)

    def hipped(self, t):
        return self.form == "hip" or (self.form == "half" and t >= self.share) or (self.form == "gablet" and t < self.share)

    # --- the straw -------------------------------------------------------------------------------

    def _ring(self, t, out, nu, nv, hip, up=0.0, ragged=0.0, rng=None):
        """The four sides at one height, as lists of points that turn left: front, right, back, left.

        Without hip only the two long sides count, and they end exactly at the gable.
        """
        x, y = self.length(t) + (out if hip else 0.0), self.run * (1 - t) + out
        z = self.low + (self.top - self.low) * t + up
        r = min(0.3, x * 0.4, y * 0.4) if hip else 0.0
        if self.form == "half":
            r = min(r, 0.02 + (t - self.share) * 1.5)  # the small slope starts on the sharp corner of the gable

        def side(ax, ay, bx, by, count, wx, wy):
            points = []
            for i in range(count + 1):
                k = i / count
                fall = rng.uniform(-ragged, 0.3 * ragged) if ragged else 0.0
                # An uneven edge moves along the slope. Else it sinks into the band below.
                far = -fall / self.pitch * (STEEP_END if wx else 1.0)
                points.append((self.cx + ax + (bx - ax) * k + wx * far, self.cy + ay + (by - ay) * k + wy * far, z + fall))
            return points

        return [side(-x + r, -y, x - r, -y, nu, 0, -1), side(x, -y + r, x, y - r, nv, 1, 0), side(x - r, y, -x + r, y, nu, 0, 1), side(-x, y - r, -x, -y + r, nv, -1, 0)]

    def straw(self, part, cell=0.6, upto=1.0, cut=None):
        """Draws the straw. cut is (x from, x to, y): a porch comes through there, before the line y."""
        start = len(part.faces)
        nu, nv, rng = max(3, round(2 * self.x / cell)), max(2, round(1.6 * self.run / cell)), part.rng
        with part.solid():
            for i in range(self.count):
                a, b = i / self.count, (i + 1) / self.count
                if b > upto + 1e-6:
                    break
                closed = self.hipped(a)
                # The top of a band ends below the edge of the next one. Else a person sees through the roof.
                foot = (-0.17, -self.deep + 0.17 * self.pitch) if i == 0 else (-0.03, -0.1)
                rings = [self._ring(a, foot[0], nu, nv, closed, up=foot[1]), self._ring(a, 0.06, nu, nv, closed, up=-0.02, ragged=0.035, rng=rng), self._ring(b if i == self.count - 1 else b - 0.01 / (self.top - self.low), 0.0, nu, nv, closed)]
                sides = [[[q for one in ring for q in one] for ring in rings]] if closed else [[ring[k] for ring in rings] for k in (0, 2)]
                for strip in sides:
                    # The color moves softly along a band, and the straw is older near the eave.
                    spin = rng.uniform(0, 6)
                    tones = []
                    for n in range(len(strip[0])):
                        age = 0.95 - i / (self.count * 0.62) + 0.22 * math.sin(n * 0.55 + spin)
                        tones.append(_mix(p.THATCH[(i * 2 + n // 3) % 4], p.OLD_THATCH[(i + n // 2) % 4], min(1.0, max(0.0, age)), rng.uniform(0.94, 1.05)))
                    part.loft(strip, lambda r, s, tones=tones: tuple(v * (0.92 if r == 0 else 1.0) for v in tones[s]), top=False, closed=closed, crease={1})
                if not closed:
                    self._ends(part, a, b)
            self._under(part, min(upto, 1.0))
            if self.form == "half" and upto > self.share:
                self._brow(part)
        if cut:
            back = part.frame.inverted()

            def stays(face):
                middle = back @ (sum(face.points[1:], face.points[0].copy()) / len(face.points))
                return not (cut[0] < middle.x < cut[1] and middle.y < cut[2])

            part.faces[start:] = [face for face in part.faces[start:] if stays(face)]

    def _brow(self, part):
        """The thickness of the small end slope, over the gable."""
        y, z = self.run * (1 - self.share), self.low + (self.top - self.low) * self.share
        for way in (-1, 1):
            x = self.cx + way * self.length(self.share)
            points = [(x, self.cy - y, z - self.deep), (x, self.cy + y, z - self.deep), (x, self.cy + y, z - 0.02), (x, self.cy - y, z - 0.02)]
            part.face(points[::way], tuple(v * 0.85 for v in part.pick(p.STRAW)))

    def _ends(self, part, a, b):
        """The cut straw at a gable."""
        for way in (-1, 1):
            for side in (-1, 1):
                x0, x1 = (self.cx + way * self.length(t) for t in (a, b))
                ya, yb = (self.cy + side * self.run * (1 - t) for t in (a, b))
                za, zb = (self.low + (self.top - self.low) * t for t in (a, b))
                tuck = 0.17 if a == 0 else 0.0  # the lowest band is round at its foot
                points = [(x0, ya, za), (x1, yb, zb), (x1, yb, zb - self.deep), (x0, ya - side * tuck, za - self.deep + tuck * self.pitch)]
                part.face(points if way * side > 0 else points[::-1], tuple(v * 0.8 for v in part.pick(p.STRAW)))

    def _under(self, part, upto):
        marks = sorted({0.0, upto, *([self.share] if self.form in ("half", "gablet") and self.share < upto else []), *([i / self.count for i in range(1, self.count) if i / self.count < 0.4] if self.form == "half" else [])})
        for a, b in zip(marks, marks[1:]):
            rings = [self._ring(t, 0.0 if t else -0.17, 6, 4, self.hipped(a), up=-self.deep + (0.0 if t else 0.17 * self.pitch)) for t in (b, a)]
            if self.hipped(a):
                part.loft([[q for one in ring for q in one] for ring in rings], p.UNDER, smooth=False, top=False)
            else:
                for k in (0, 2):
                    part.loft([ring[k] for ring in rings], p.UNDER, smooth=False, top=False, closed=False)

    # --- what holds it and what closes it --------------------------------------------------------

    def cap(self, part, wide=0.62, rods=True, gap=None):
        """A saddle of fresh straw on the ridge, with a wavy edge and hazel rods. No rod goes through gap, from x to x."""
        long = self.length(1.0) + 0.06
        count = max(4, round(long * 2 / 0.5))
        rings = []
        for i in range(count + 1):
            x = self.cx - long + 2 * long * i / count
            w = wide * (1.0 if i % 2 else 0.8)
            low, edge = self.top - self.pitch * w - 0.12, self.top - self.pitch * w + 0.12
            rings.append([(x, self.cy + y, z) for y, z in ((-w, low), (w, low), (w, edge), (0.16, self.top + 0.05), (0, self.top + 0.15), (-0.16, self.top + 0.05), (-w, edge))])
        part.loft(rings, lambda _r, _s: part.pick(p.STRAW, 0.03), smooth=False, bottom=True)
        if not rods:
            return
        for side in (-1, 1):
            high, low = 0.2, wide * 0.72

            def at(x, w, side=side):
                return (x, self.cy + side * w, self.top - self.pitch * w + 0.165)

            stops = [self.cx - long, *(gap or ()), self.cx + long]
            for a, b in zip(stops[::2], stops[1::2]):
                part.beam(at(a, low), at(b, low), 0.045, 0.045, p.WITHY, ends=False)
            pairs = max(2, round(long * 2 / 0.75))
            for i in range(pairs):
                a, b = (self.cx - long + 2 * long * (i + k) / pairs for k in (0.08, 0.92))
                if gap and a < gap[1] and b > gap[0]:
                    continue
                part.beam(at(a, low), at(b, high), 0.035, 0.035, p.OAK, ends=False)
                part.beam(at(b, low), at(a, high), 0.035, 0.04, p.OAK, ends=False)

    def rafters(self, part, step=1.1, color=None, ridge=True, battens=0, reach=0.93, ends=True):
        """Round poles under the straw. The site shows them with battens and without the straw."""
        long = self.length(1.0) if self.form != "gable" else self.x - 0.12
        count = max(2, round(2 * long / step))
        drop = self.deep + 0.055 * math.sqrt(1 + self.pitch**2) + 0.02

        def at(x, y):
            return (x, self.cy + y, self.top - self.pitch * abs(y) - drop)

        for i in range(count + 1):
            x = self.cx - long + 2 * long * i / count
            for side in (-1, 1):
                part.rod(at(x, side * self.run * reach), at(x, side * 0.03), 0.055, color or p.OAK, sides=5)
        if ends and self.form in ("hip", "gablet"):
            for way in (-1, 1):
                for k in (-0.75, -0.25, 0.25, 0.75):
                    x, y = self.cx + way * (self.x - 0.25), self.cy + k * self.run
                    s = 1.0 if self.form == "hip" else self.share
                    t = max(0.0, min(s, 1 - abs(k) * 0.3))
                    part.rod((x, y, self.low - drop + 0.3), (self.cx + way * self.length(t), self.cy + k * self.run * (1 - t), self.low + (self.top - self.low) * t - drop - 0.03), 0.05, color or p.OAK, sides=5)
        if ridge:
            part.rod((self.cx - long - 0.1, self.cy, self.top - drop - 0.06), (self.cx + long + 0.1, self.cy, self.top - drop - 0.06), 0.085, p.OAK, sides=6)
        for n in range(battens):
            t = (n + 0.5) / battens
            y, x = self.run * (1 - t), self.length(t) - 0.05
            z = self.top - self.pitch * y - drop + 0.085
            for side in (-1, 1):
                part.beam((self.cx - x, self.cy + side * y, z), (self.cx + x, self.cy + side * y, z), 0.05, 0.04, p.WITHY)

    def gable(self, part, x, way, color, thick=0.2, low=None, planks=False, hole=True):
        """The wall in the end of the roof, from the height `low` to the straw. way is 1 when it looks to +x."""
        low, steps = self.z if low is None else low, 8
        limit = self.low + (self.top - self.low) * self.share - self.deep if self.form == "half" else 99
        # Only as wide as the straw is over the wall.
        half = min(self.half, (self.top - self.deep - low) / self.pitch)
        for face, at in ((way, x), (-way, x - way * thick)):
            for i in range(steps):
                a, b = self.cy - half + 2 * half * i / steps, self.cy - half + 2 * half * (i + 1) / steps
                ha, hb = (min(limit, self.under(y) + 0.04) for y in (a, b))
                points = [(at, a, low), (at, b, low), (at, b, max(low + 0.002, hb)), (at, a, max(low + 0.002, ha))]
                part.face(points if face > 0 else points[::-1], part.pick(color, 0.02))
        if planks:
            for i in range(1, steps * 2):
                y = self.cy - half + half * i / steps
                tall = min(limit, self.under(y)) - low - 0.06
                if tall > 0.15:
                    part.box(x + way * 0.02, y, low, 0.05, 0.06, tall, p.OAK, bevel=0.0)
        part.beam((x + way * 0.03, self.cy - self.half - 0.05, low + 0.02), (x + way * 0.03, self.cy + self.half + 0.05, low + 0.02), 0.16, 0.18, p.OAK)
        if hole:
            # The smoke goes out here.
            z = min(limit, self.top - self.deep) - 0.95
            with part.placed(x, self.cy, z, turn=90 * way):
                with part.solid():
                    for y, k, tone in ((-0.03, 1.0, p.OAK[0]), (-0.045, 0.72, p.SOOT)):
                        part.face([(-0.36 * k, y, 0.05 - 0.05 * k), (0.36 * k, y, 0.05 - 0.05 * k), (0, y, 0.05 + 0.5 * k)], tone)

    def boards(self, part, color, ways=(-1, 1), cross=0.5, wide=0.22, tip=None):
        """Boards on the edge of a gable. With a large `cross` they pass over the ridge, as two horns."""
        for way in ways:
            for side in (-1, 1):
                t0 = self.share if self.form == "gablet" else 0.0
                x = self.cx + way * (self.length(1.0) + 0.08 + (0.035 if side > 0 else -0.035))
                y0 = self.run * (1 - t0) + (0.0 if t0 else 0.04)
                a, b = (x, self.cy + side * y0, self.top - self.pitch * y0 - 0.1), (x, self.cy - side * cross, self.top + self.pitch * cross - 0.1)
                part.beam(a, b, 0.065, wide, color, up=(0, 0, 1))
                if tip:
                    # The painted end of the horn is a little thicker than the board.
                    k = 0.26 / math.dist(a, b)
                    part.beam([v + (u - v) * k for u, v in zip(a, b)], [v - (u - v) * k * 0.15 for u, v in zip(a, b)], 0.1, wide + 0.05, tip, up=(0, 0, 1))
