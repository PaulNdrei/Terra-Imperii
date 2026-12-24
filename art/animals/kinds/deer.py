"""The red deer of Europe: a stag, a doe and a fawn.

Real ones, at the withers: a stag 1.05 to 1.30 m, a doe 0.95 to 1.15 m. The trunk is a little longer than high, the
chest is half of the height, and the head is a little more than a third. Here the head, the eyes and the legs are a bit
larger and thicker, as with the people.
"""

import numpy as np

from kit.mesh import FIXED, SKIN, ellipse, rgb
from shapes import parts
from shapes.beast import HEAD, Beast
from shapes.measures import Measures
from shapes.parts import HEAD_WAY
from shapes.surface import Tube, smooth, unit

STAG = Measures(height=1.20, legs=1.05, neck=0.96, neck_thick=1.22, throat=0.045, depth=1.05, width=1.06, haunch=1.03, head=1.0, bone=0.99, ear=0.86, muzzle=1.04)
DOE = Measures(legs=1.08, bone=0.92)
# A young animal has long legs, a short neck and a round head with a small muzzle.
SMALL_HEAD = [(s, w * 1.17, up * 1.20, low * 1.10) if s < 0.5 else (s, w * 1.04, up * 1.05, low * 0.98) for s, w, up, low in HEAD]
FAWN = Measures(height=0.68, length=0.84, legs=1.18, neck=0.76, neck_thick=0.96, head=1.12, bone=1.20, ear=1.28, width=0.98, haunch=0.88, depth=0.92, forms={"HEAD": SMALL_HEAD})

COAT, BACK, BELLY, LEG, CREAM = rgb("966B4A"), rgb("6D4A35"), rgb("D6BC97"), rgb("73503A"), rgb("F0E2C8")
MANE, NOSE, FACE = rgb("5F4231"), rgb("33251F"), rgb("93705A")
FAWN_COAT, FAWN_BACK, SPOT = rgb("A46A41"), rgb("7E4C30"), rgb("F3E2C4")
BONE, TIP = rgb("86684C"), rgb("E6D7B9")


def _mix(a, b, share):
    share = np.asarray(share)[:, None]
    return a * (1 - share) + np.asarray(b) * share


def paint(coat, back, mane=0.0):
    """Darker on the back, light below, cream around the tail, and a pale muzzle with a dark nose."""

    def colors(points, normals, beast):
        h, m, rest = beast.tall, beast.m, beast.rest
        x, y, z = points.T
        color = np.tile(np.array(coat), (len(points), 1))
        trunk = smooth(-0.56 * h, -0.36 * h, y / m.length)
        color = _mix(color, back, smooth(0.25, 0.95, normals[:, 2]) * 0.80 * trunk)
        belly = beast.rest["FLowerL"][2]
        color = _mix(color, BELLY, smooth(-0.10, -0.75, normals[:, 2]) * smooth(belly - 0.02 * h, belly + 0.03 * h, z) * trunk)
        color = _mix(color, LEG, smooth(belly + 0.02 * h, belly - 0.16 * h, z) * 0.85)
        inner = smooth(0.35, 0.85, -np.sign(x) * normals[:, 0]) * smooth(belly * 0.45, belly * 0.9, z) * smooth(belly * 1.5, belly * 1.1, z)
        color = _mix(color, BELLY, inner * 0.7)
        color = color * (1 - 0.20 * beast.seam(points)[:, None])
        # The mane of a stag is on the neck and the breast.
        neck = smooth(rest["Chest"][1] - 0.16 * h, rest["Neck"][1], y) * smooth(belly, belly + 0.10 * h, z)
        color = _mix(color, MANE, neck * mane)
        # The mirror: the light place around the tail, which the others follow in a flight.
        tail = rest["Tail"]
        away = np.sqrt((x / 0.105) ** 2 + ((y - tail[1]) / 0.12) ** 2 + ((z - tail[2] + 0.085 * h) / 0.135) ** 2) / h
        color = _mix(color, CREAM, smooth(1.12, 0.86, away))
        return _head(color, points, normals, beast)

    return colors


def _head(color, points, normals, beast):
    from_poll = points - beast.rest["Head"]
    along = from_poll @ HEAD_WAY / beast.head_long
    over = unit(np.array((0, -0.51, 0.86)))
    high = (from_poll @ over) / beast.head_long
    near = smooth(0.75, 0.45, np.linalg.norm(from_poll - HEAD_WAY * np.clip(along, 0, 1)[:, None] * beast.head_long, axis=1) / beast.head_long)
    head = smooth(0.02, 0.22, along) * near
    color = _mix(color, FACE, head * 0.55)
    # Light around the eye, below the jaw and at the lips. The front corner of the eye has a dark line.
    eye, _ = parts.on_head(beast, 0.345, 113)
    spot = np.abs(points * (1, 0, 0)) + points * (0, 1, 1)
    far = np.linalg.norm(spot - eye, axis=1) / beast.head_long
    color = _mix(color, BELLY, smooth(0.20, 0.10, far) * near * 0.45)
    color = _mix(color, BELLY, smooth(0.0, -0.13, high) * head * smooth(1.0, 0.75, along) * 0.8)
    color = _mix(color, CREAM, smooth(0.78, 0.87, along) * smooth(0.050, 0.0, high) * near)
    # The bridge of the nose is dark, and the nose itself is nearly black.
    color = _mix(color, LEG, smooth(0.55, 0.85, along) * smooth(0.04, 0.09, high) * near * 0.7)
    return _mix(color, NOSE, smooth(0.93, 0.975, along) * smooth(-0.030, 0.000, high) * near)


def tail(beast, long=0.135):
    """Short. It is red on the top and cream below."""
    h = beast.tall
    base, way = beast.rest["Tail"] + np.array((0, -0.012, 0.0)) * h, unit(np.array((0, 0.50, -1.0)))
    rows = [(base + way * t * long * h, w * h, w * 0.7 * h, w * 0.7 * h) for t, w in ((0, 0.026), (0.35, 0.034), (0.75, 0.028), (1, 0.006))]
    tube = Tube(rows, up=(0, 1, 0))
    sides = beast.skin.by_level(7, 5, 3, 3)
    rings = [[tube.ring(r, sides, np.pi / sides)[0] + w for w in tube.ring(r, sides, np.pi / sides)[1]] for r in beast.skin.by_level((0, 0.5, 1, 2, 3), (0, 1, 2, 3), (0, 1, 3), (0, 1, 3))]
    half = sides / 2

    def weigh(_, row):
        return {f"Tail{row + 1 if row else str()}": 1.0} if row < 4 else {"Tail4": 1.0}

    def shade(_, i):
        return COAT if 1 <= i + 0.5 <= sides - 1 and abs(i + 0.5 - half) < half * 0.62 else CREAM

    beast.skin.loft(rings, weigh, SKIN, shade, flip=beast._turned(rings), end=True)


def antlers(beast):
    """One beam to the back, the sides and up, two tines low at the front, one in the middle and a crown of three."""
    h, skin = beast.tall, beast.skin
    top = beast.rest["Head"]
    beam = [(0.036, -0.030, 0.050), (0.085, 0.030, 0.105), (0.190, 0.085, 0.200), (0.275, 0.090, 0.330), (0.300, 0.045, 0.470), (0.290, -0.005, 0.560)]
    tines = [
        [(0.050, -0.012, 0.068), (0.070, -0.120, 0.080), (0.090, -0.180, 0.165)],
        [(0.100, 0.038, 0.118), (0.130, -0.060, 0.155), (0.150, -0.105, 0.235)],
        [(0.262, 0.090, 0.295), (0.290, 0.000, 0.330), (0.290, -0.055, 0.405)],
        [(0.302, 0.050, 0.455), (0.355, 0.055, 0.520), (0.375, 0.040, 0.590)],
        [(0.302, 0.055, 0.450), (0.290, 0.110, 0.510), (0.270, 0.125, 0.575)],
    ]
    keep = skin.by_level(5, 5, 3, 1)
    bone = lambda *_: {"Head": 1.0}  # noqa: E731
    for sign in (1, -1):
        for line, thick in [(beam, 0.0190)] + [(tine, 0.0130) for tine in tines[:keep]]:
            count = len(line) - 1
            rows = [(top + np.array((x * sign, y, z)) * h, *([max(thick * h * (1 - 0.62 * i / count if line is beam else 1 - 0.80 * i / count), 0.002)] * 3)) for i, (x, y, z) in enumerate(line)]
            tube = Tube(rows, up=(0, -1, 0.3))
            sides = skin.by_level(6, 4, 3, 3)
            steps = np.linspace(0, count, skin.by_level(count * 2 + 1, count + 1, 3 if count < 4 else 4, 3))
            rings = []
            for step in steps:
                middle, ways = tube.ring(step, sides)
                rings.append([middle + w for w in ways])
            rings.append([np.array(rings[-1]).mean(0) + (np.array(rings[-1]).mean(0) - np.array(rings[-2]).mean(0)) * 0.35] * sides)
            shares = [*steps / count, 1]

            def shade(row, _, shares=shares, beam=line is beam):
                light = shares[row] ** 2 * (0.65 if beam else 1.0)
                return tuple(a * (1 - light) + b * light for a, b in zip(BONE, TIP))

            skin.loft(rings, bone, FIXED, shade, flip=beast._turned(rings))
        if skin.level == 0:
            # The burr, where the antler leaves the skin.
            start, end = (top + np.array((x * sign, y, z)) * h for x, y, z in ((0.034, -0.032, 0.046), (0.041, -0.024, 0.056)))
            burr = Tube([(start, 0.024 * h, 0.024 * h, 0.024 * h), (end, 0.022 * h, 0.022 * h, 0.022 * h)], up=(0, -1, 0.3))
            rings = [[burr.ring(r, 7)[0] + w for w in burr.ring(r, 7)[1]] for r in (0, 1)]
            skin.loft(rings, bone, FIXED, BONE, start=True, end=True, flip=beast._turned(rings))


def spots(beast):
    """Rows of light spots along the body. They lie on the skin and move with it."""
    if beast.level > 1:
        return
    any_ = np.random.default_rng(7)
    h, trunk = beast.tall, beast.trunk
    for sign in (1, -1):
        # The row beside the back and the lowest row are nearly lines. The others are loose.
        for angle, count, loose in ((166, 15, 2), (147, 9, 7), (128, 10, 8), (109, 9, 8), (90, 8, 7), (72, 10, 3)):
            for i in range(count):
                row = 1.1 + (6.0 if angle > 80 else 4.6) * (i + any_.uniform(0.05, 0.95)) / count
                point = np.array(beast.body.skin(trunk, row, 1, np.radians((angle + any_.uniform(-loose, loose)) * sign), 1.5))
                normal = beast.body.normal(point)[0]
                along = unit(np.array((0, -1.0, 0)) - normal * -normal[1])
                across = np.cross(normal, along)
                size = h * any_.uniform(0.0085, 0.0145)
                sides = beast.skin.by_level(6, 4)
                turn = 2 * np.pi * np.arange(sides) / sides
                ring = np.array([point[0] + along * np.cos(a) * size * 1.45 + across * np.sin(a) * size for a in turn])
                # Each corner goes down to the skin, so no spot stands out.
                for _ in range(2):
                    ring -= beast.body.normal(ring) * (beast.body.distance(ring) - 0.0035)[:, None]
                known = {tuple(p): w for p, w in zip(ring, beast.weights(ring))}
                first = len(beast.skin.points)
                beast.skin.patch(list(ring), lambda p, known=known: known[tuple(p)], SKIN, SPOT)
                for n, light in zip(range(first, len(beast.skin.points)), beast.body.normal(ring)):
                    beast.skin.normals[n] = light


def stag(level):
    beast = Beast(STAG, paint(COAT, BACK, mane=0.85), level).make()
    parts.ear(beast, outside=MANE, out=(0.88, 0.30, 0.36))
    parts.eyes(beast, size=0.072)
    parts.mouth(beast)
    antlers(beast)
    tail(beast)
    return beast.done()


def doe(level):
    beast = Beast(DOE, paint(COAT, BACK), level).make()
    parts.ear(beast)
    parts.eyes(beast)
    parts.mouth(beast)
    tail(beast)
    return beast.done()


def fawn(level):
    beast = Beast(FAWN, paint(FAWN_COAT, FAWN_BACK), level).make()
    parts.ear(beast)
    parts.eyes(beast, size=0.104)
    parts.mouth(beast)
    spots(beast)
    tail(beast, 0.12)
    return beast.done()
