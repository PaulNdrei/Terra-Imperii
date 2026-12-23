"""Hair, beards and hats. A cap is a shell over the head between two lines."""

import math

import numpy as np

from kit.mesh import FIXED, HAIR, rgb, smooth
from kit.weights import NECK

from .head import HEAD, place, spot

TOP = 0.256


def cap(skin, face, low, high=None, thick=0.016, rows=4, slot=HAIR, span=180, waves=0.0, weigh=HEAD):
    """`low(angle)` and `high(angle)` give the height of the border, over the chin. Without `high` the cap is closed."""
    rows = max(2, rows - skin.level)
    sides = skin.by_level(14, 9, 6, 4)
    closed = span >= 180
    count = sides if closed else skin.by_level(9, 6, 4, 3)
    angles = [360 * i / count if closed else -span + 2 * span * i / (count - 1) for i in range(count)]
    lift = (thick(0) if callable(thick) else thick) + 0.004 * min(skin.level, 2)

    # The hair ends in uneven locks, but not on the forehead, where the face needs a clear line.
    uneven = (0.004, -0.013, 0.007, -0.006, 0.011) if slot == HAIR and skin.level < 2 else (0,)

    def ring(share, out):
        points = []
        for i, angle in enumerate(angles):
            a = (angle + 180) % 360 - 180
            bottom, top = low(a), high(a) if high else TOP
            if abs(a) > 50:
                bottom += uneven[i % len(uneven)]
            size = (thick(a) if callable(thick) else thick) + 0.003 * min(skin.level, 2)
            curl = waves * (1 if (i + round(share * rows)) % 2 else -1) if skin.level < 2 else 0
            points.append(spot(face, angle, bottom + (top - bottom) * share, size * out + curl))
        return points

    rings = [ring(0, -0.15)] if skin.level < 2 else []
    rings += [ring(r / rows, 0.75 if r == 0 else 1.0) for r in range(rows + 1)]
    if high:
        rings.append(ring(1, -0.1))

    def shade(row, side):
        # Locks: each side of the cap has its own light.
        light = 0.93 + 0.11 * ((side * 7) % 5) / 4 + 0.02 * (row % 2)
        return (light, light, light)

    if high:
        skin.loft(rings, weigh, slot, shade, closed=closed)
        return
    skin.loft(rings, weigh, slot, shade, closed=closed)
    # The crown closes with a low dome.
    middle = place(face, (0, 0.004, 0.270 + lift))
    last = [place(face, (math.sin(a) * 0.050, 0.004 - math.cos(a) * 0.056, 0.266 + lift)) for a in np.radians(angles)]
    skin.loft([rings[-1], last], weigh, slot, shade)
    for i in range(count):
        skin.patch([last[i], last[(i + 1) % count], middle], weigh, slot, shade(2, i))


def line(front, side, back):
    """The border of the hair: at the forehead, over the ears and at the neck."""

    def height(angle):
        a = abs(angle)
        if a < 90:
            return front + (side - front) * smooth(35, 80, a)
        return side + (back - side) * smooth(100, 140, a)

    return height


def locks(skin, face, places):
    """Loose points of hair. Each is (angle, height, angle of the tip, height of the tip, distance of the tip)."""
    if skin.level > 0:
        return
    for i, (angle, height, tip_angle, tip_height, out) in enumerate(places):
        a, b = spot(face, angle - 15, height, 0.013), spot(face, angle + 15, height, 0.013)
        ridge = spot(face, angle, height + 0.006, 0.024)
        tip = spot(face, tip_angle, tip_height, out)
        light = 0.95 + 0.05 * (i % 3)
        skin.patch([ridge, a, tip], HEAD, HAIR, (light,) * 3)
        skin.patch([b, ridge, tip], HEAD, HAIR, (light * 0.95,) * 3)


CROWN = [(15, 0.232, 38, 0.205, 0.029), (85, 0.236, 112, 0.200, 0.028), (150, 0.228, 172, 0.185, 0.027), (215, 0.236, 236, 0.198, 0.029), (290, 0.232, 312, 0.206, 0.029)]
NECK_LOCKS = [(140, 0.082, 134, 0.040, 0.012), (166, 0.076, 170, 0.034, 0.013), (194, 0.076, 188, 0.036, 0.013), (221, 0.082, 227, 0.041, 0.012)]


def cropped(skin, face):
    cap(skin, face, line(0.205, 0.150, 0.064), thick=0.014, rows=4)
    locks(skin, face, CROWN + NECK_LOCKS)
    if skin.level == 0:
        # A fringe of small locks on the forehead, as on the Roman statues.
        for i in range(6):
            angle = -40 + 16 * i
            points = [spot(face, angle - 9, 0.212, 0.016), spot(face, angle + 2, 0.184, 0.010), spot(face, angle + 9, 0.212, 0.016)]
            skin.patch(points, HEAD, HAIR, (0.94, 0.94, 0.94) if i % 2 else (1.04, 1.04, 1.04))


def curly(skin, face):
    cap(skin, face, line(0.198, 0.128, 0.050), thick=0.026, rows=5, waves=0.011)
    locks(skin, face, [(a, h + 0.004, t, u, out + 0.012) for a, h, t, u, out in CROWN])


def rim(skin, face):
    """The hair of an old man: only around the back."""
    sides = skin.by_level(9, 6, 4, 3)
    rings = []
    for share, out in ((0, 0.0), (0.1, 0.016), (0.6, 0.019), (1, 0.012), (1.02, 0.0)):
        ring = []
        for i in range(sides):
            angle = 82 + 196 * i / (sides - 1)
            away = abs(angle - 180)
            low = 0.060 + 0.085 * smooth(45, 85, away)
            high = 0.222 - 0.045 * smooth(30, 95, away)
            ring.append(spot(face, angle, low + (high - low) * share, out))
        rings.append(ring)
    skin.loft(rings, HEAD, HAIR, lambda r, s: (0.96 + 0.06 * (s % 2),) * 3, closed=False)


def beard(skin, face, long=0.0, mustache=True):
    """Around the mouth, from ear to ear."""
    sides = skin.by_level(9, 7, 4, 3)
    rings = []
    for share, out in ((1.0, 0.0), (0.92, 0.010), (0.45, 0.019), (0.0, 0.016), (-0.3, -0.012)):
        ring = []
        for i in range(sides):
            angle = -98 + 196 * i / (sides - 1)
            front = 1 - smooth(18, 60, abs(angle))
            high = 0.128 - 0.084 * smooth(88, 40, abs(angle))
            low = 0.004 - long * front if share <= 0.45 else 0.004
            p = spot(face, angle, max(low + (high - low) * max(share, 0), 0.0), out)
            if share <= 0:
                p[2] -= (long * front + 0.006) * face.size
                p[1] += long * 0.15
            ring.append(p)
        rings.append(ring)
    skin.loft(rings[::-1], HEAD, HAIR, lambda r, s: (0.95 + 0.06 * ((s + r) % 2),) * 3, closed=False)
    if mustache and skin.level == 0:
        for sign in (1, -1):
            points = [spot(face, a * sign, h, o) for a, h, o in ((0, 0.075, 0.012), (0, 0.062, 0.012), (22, 0.052, 0.010), (24, 0.062, 0.010))]
            skin.patch(points if sign > 0 else points[::-1], HEAD, HAIR, (1, 1, 1))


def parted(skin, face, back=0.070, thick=0.017):
    """Long hair, parted in the middle and pulled to the back."""
    cap(skin, face, line(0.212, 0.112, back), thick=lambda a: thick + 0.006 * smooth(8, 40, abs(a)) * smooth(130, 60, abs(a)), rows=5)


def bun(skin, face):
    parted(skin, face)
    center = place(face, (0, 0.128, 0.150))
    skin.ball(center, np.array((0.048, 0.042, 0.046)) * face.size, HEAD, HAIR, (1.02, 1.02, 1.02), sides=skin.by_level(8, 6, 4), rows=3)
    if skin.level == 0:
        # A ribbon goes around the bun.
        ring = [place(face, (math.sin(a) * 0.040, 0.100, 0.150 + math.cos(a) * 0.040)) for a in np.linspace(0, math.tau, 9)[:-1]]
        outer = [place(face, (math.sin(a) * 0.044, 0.112, 0.150 + math.cos(a) * 0.044)) for a in np.linspace(0, math.tau, 9)[:-1]]
        skin.loft([ring, outer], HEAD, FIXED, rgb("B0503A"), flip=True)


def high_bun(skin, face):
    parted(skin, face)
    center = place(face, (0, 0.050, 0.288))
    skin.ball(center, np.array((0.046, 0.046, 0.040)) * face.size, HEAD, HAIR, (1.02, 1.02, 1.02), sides=skin.by_level(8, 6, 4), rows=3)


def tail(skin, face, x, y, height, length, wide, bone_low="Chest"):
    """A braid that hangs from the head. Its end moves with the back."""
    start = place(face, (x, y, height))
    links = skin.by_level(6, 4, 2, 1)

    def weigh(p, _=None):
        share = smooth(start[2] - 0.05, NECK - 0.06, p[2])
        return {"Head": 1 - share, bone_low: share} if bone_low != "Head" else {"Head": 1}

    rings = []
    for i in range(links + 1):
        for part, size in ((0.0, 0.62), (0.5, 1.0)) if skin.level == 0 else ((0.0, 0.9),):
            t = min((i + part) / (links + 0.5), 1)
            size *= wide * (1.0 - 0.45 * t)
            sides = skin.by_level(6, 5, 4, 3)
            y_at = start[1] + 0.028 * math.sin(min(t * 2, 1) * math.pi / 2)
            rings.append([
                (start[0] * (1 + 0.15 * t) + math.sin(a) * size, y_at - math.cos(a) * size, start[2] - length * t)
                for a in (math.tau * k / sides for k in range(sides))
            ])  # fmt: skip
    skin.loft(rings, weigh, HAIR, lambda r, s: (0.9 + 0.12 * (r % 2),) * 3, flip=True, end=True, start=True)


def braid(skin, face):
    parted(skin, face)
    tail(skin, face, 0, 0.120, 0.120, 0.30, 0.030)


def pigtails(skin, face):
    parted(skin, face, back=0.060)
    for sign in (1, -1):
        tail(skin, face, 0.098 * sign, 0.040, 0.110, 0.16, 0.030, "Head")


def bob(skin, face):
    """Loose hair to the neck."""
    cap(skin, face, lambda a: 0.205 - 0.165 * smooth(38, 72, abs(a)), thick=lambda a: 0.017 + 0.014 * smooth(50, 110, abs(a)), rows=5)


def straw_hat(skin, face):
    """The wide hat of a farmer. Its color is fixed."""
    straw, band = rgb("DDB75F"), rgb("8F4133")
    sides = skin.by_level(14, 9, 6, 4)
    rows = [(0.198, 0.235, 0), (0.212, 0.232, 3), (0.225, 0.133, 3), (0.250, 0.122, 1), (0.290, 0.095, 2), (0.303, 0.045, 3)]
    rows = [row for row in rows if row[2] >= skin.level]
    rings = []
    for height, radius, _ in rows:
        points = [(math.sin(a) * radius, 0.004 - math.cos(a) * radius, height - 0.022 * abs(math.sin(a)) * (radius > 0.2)) for a in (math.tau * i / sides for i in range(sides))]
        rings.append([place(face, p) for p in points])

    def shade(row, side):
        if skin.level == 0 and row == 2:
            return band
        light = 0.93 + 0.12 * (side % 2)
        return tuple(min(1, c * light) for c in straw)

    skin.loft(rings, HEAD, FIXED, shade, start=True, end=True)
