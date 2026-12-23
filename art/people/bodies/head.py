"""The head and the face. All the heads have one shape, and the numbers of a `Face` change it."""

import math
from dataclasses import dataclass

import numpy as np

from kit.mesh import FIXED, HAIR, SKIN, ellipse, rgb
from kit.skeleton import INDEX, REST
from kit.weights import NECK, fixed

from .face import Drape, add_face

BASE = REST[INDEX["Head"]]
HEAD = fixed("Head")
INK = rgb("3A2A22")
EYE_WHITE = rgb("F6EBDD")


@dataclass
class Face:
    size: float = 1.0  # of the whole head
    jaw: float = 1.0  # the width of the lower part
    eyes: float = 1.0
    brow: float = 0.006  # the thickness of an eyebrow
    nose: float = 1.0
    lips: tuple = (0.80, 0.52, 0.47)
    old: bool = False
    chin: float = 1.0
    lid: float = 0.94  # how open the eyes are
    iris: tuple = rgb("6B4428")


# Height over the chin, half width, half depth, middle in depth, last level that needs the row.
ROWS = [
    (0.000, 0.040, 0.045, -0.050, 1),
    (0.018, 0.070, 0.074, -0.040, 3),
    (0.055, 0.090, 0.098, -0.026, 1),
    (0.100, 0.103, 0.113, -0.014, 0),
    (0.150, 0.110, 0.121, -0.006, 3),
    (0.205, 0.105, 0.116, -0.002, 1),
    (0.247, 0.080, 0.090, 0.002, 2),
    (0.268, 0.042, 0.048, 0.003, 3),
]
# The same rows of a head that somebody sees from near.
NEAR_ROWS = (0.0, 0.010, 0.024, 0.040, 0.056, 0.074, 0.094, 0.112, 0.127, 0.142, 0.156, 0.171, 0.190, 0.215, 0.247, 0.268)
NEAR_SIDES = (0, 9, 19, 30, 42, 56, 74, 96, 122, 150, 180, 210, 238, 264, 286, 304, 318, 330, 341, 351)
CHIN = BASE[2] - 0.012


def bump(face, x, height):
    """How far the front of the face comes out of the simple egg: brow, cheeks, mouth and chin."""

    def hill(at_x, at_height, wide, high):
        return math.exp(-(((abs(x) - at_x) / wide) ** 2) - ((height - at_height) / high) ** 2)

    thin = 1.0 if face.old else 0.0
    return (
        0.0050 * hill(0.030, 0.168, 0.038, 0.012)
        - 0.0085 * hill(0.041, 0.138, 0.021, 0.017)
        + (0.0060 - 0.002 * thin) * hill(0.056, 0.100 + 0.008 * thin, 0.024, 0.020)
        - 0.0040 * thin * hill(0.062, 0.066, 0.016, 0.022)
        + 0.0070 * hill(0.0, 0.066, 0.030, 0.020)
        - 0.0030 * hill(0.0, 0.040, 0.030, 0.008)
        + 0.0080 * face.chin * hill(0.0, 0.018, 0.028, 0.017)
    )


def width(face, height):
    """The jaw narrows only the lower half."""
    return 1 + (face.jaw - 1) * max(0.0, 1 - height / 0.13)


def outline(face, height):
    """Half width, half depth and middle of the head at a height over the chin."""
    values = [np.interp(height, [row[0] for row in ROWS], [row[i] for row in ROWS]) for i in (1, 2, 3)]
    return values[0] * width(face, height), values[1], values[2]


def spot(face, angle, height, out=0.0):
    """A point on the head. Angle 0 is the front, 90 is the left ear. `out` is the distance over the skin."""
    rx, ry, cy = outline(face, height)
    a = math.radians(angle)
    p = np.array((math.sin(a) * (rx + out), cy - math.cos(a) * (ry + out), height))
    return place(face, p)


def place(face, p):
    """From the frame of the head, with the chin at 0, to the body."""
    return np.array((p[0], p[1], p[2])) * face.size + (0, BASE[1] - 0.004, CHIN)


def add_head(skin, face):
    sides = skin.by_level(12, 9, 6, 4)
    rings = []
    for height, rx, ry, cy in skin.rows(ROWS):
        ring = ellipse(sides, rx * width(face, height), ry, cy=cy, z=height, power=2.25)
        rings.append([place(face, p) for p in ring])

    def shade(row, side):
        # Warm cheeks and a soft shade under the jaw.
        return (0.93, 0.88, 0.86) if row == 0 and skin.level < 2 else (1.0, 1.0, 1.0)

    if skin.level == 0:
        _near_head(skin, face)
        return
    skin.loft(rings, HEAD, SKIN, shade, start=skin.level < 2, end=True)
    if skin.level < 2:
        _features(skin, face)


def _near_head(skin, face):
    rings = []
    for height in NEAR_ROWS:
        rx, ry, cy = outline(face, height)
        ring = []
        for side in NEAR_SIDES:
            a = math.radians(side)
            s, c = math.sin(a), math.cos(a)
            x = math.copysign(abs(s) ** (2 / 2.25), s) * rx
            y = cy - math.copysign(abs(c) ** (2 / 2.25), c) * ry
            ring.append(place(face, (x, y - bump(face, x, height) * max(c, 0) ** 0.5, height)))
        rings.append(ring)
    first = len(skin.faces)
    # The top is round, because an old man has no hair there.
    rings.append([place(face, (0, ROWS[-1][3], 0.276))] * len(NEAR_SIDES))
    skin.loft(rings, HEAD, SKIN, (1.0, 1.0, 1.0), start=True)
    add_face(skin, face, Drape(skin, first, face))
    for sign in (1, -1):
        _ear(skin, face, sign)


def _features(skin, face):
    near = skin.level == 0
    if near:
        for sign in (1, -1):
            _ear(skin, face, sign)
    _nose(skin, face)
    for sign in (1, -1):
        _eye(skin, face, sign, near)
    if near:
        _mouth(skin, face)


def _oval(skin, face, x, height, wide, high, out, color, slot=FIXED, sides=8, lean=0.0):
    points = []
    for i in range(sides):
        a = math.tau * i / sides
        px = x + math.cos(a) * wide + math.sin(a) * lean
        points.append(_front(face, px, height + math.sin(a) * high, out))
    skin.patch(points, HEAD, slot, color)


def _front(face, x, height, out):
    """A point on the front of the head, over x."""
    rx, ry, cy = outline(face, height)
    s = min(abs(x) / rx, 0.98)
    y = cy - ry * (1 - s**2.25) ** (1 / 2.25) - out
    return place(face, (x, y, height))


def _eye(skin, face, sign, near):
    x, e = 0.041 * sign, face.eyes
    if near:
        _oval(skin, face, x, 0.137, 0.0175 * e, 0.0150 * e, 0.0030, EYE_WHITE)
        _oval(skin, face, x - 0.0015 * sign, 0.136, 0.0118 * e, 0.0138 * e, 0.0052, INK)
        _oval(skin, face, x + 0.003, 0.1415, 0.0032 * e, 0.0038 * e, 0.0066, (1, 1, 1), sides=4)
        # The eyelid and the eyebrow.
        lid = [(0.021 * e, 0.0075 * e), (0.013 * e, 0.0195 * e), (-0.013 * e, 0.0195 * e), (-0.021 * e, 0.0075 * e), (0.0, 0.0128 * e)]
        skin.patch([_front(face, x + a, 0.137 + b, 0.0068) for a, b in lid], HEAD, SKIN, (0.86, 0.76, 0.73))
    else:
        _oval(skin, face, x, 0.136, 0.014 * e, 0.017 * e, 0.004, INK, sides=5)
    b = face.brow
    ends = [(-0.021, 0.002), (0.020, -0.003), (0.024, -0.004 + b * 0.4), (0.002, 0.004 + b), (-0.021, 0.003 + b)]
    if sign < 0:
        ends = [(-dx, dy) for dx, dy in ends][::-1]
    skin.patch([_front(face, x + dx, 0.170 + dy, 0.006) for dx, dy in ends], HEAD, HAIR, (0.86, 0.84, 0.84))


def _nose(skin, face):
    n = face.nose
    top, tip = _front(face, 0, 0.142, 0.001), _front(face, 0, 0.090, 0.028 * n)
    left, right = _front(face, 0.017 * n, 0.082, 0.0), _front(face, -0.017 * n, 0.082, 0.0)
    under = _front(face, 0, 0.078, 0.004)
    bridge_l, bridge_r = _front(face, 0.010, 0.128, 0.0), _front(face, -0.010, 0.128, 0.0)
    light, side, dark = (1.03, 0.98, 0.96), (0.97, 0.91, 0.89), (0.80, 0.68, 0.65)
    for points, color in (
        ([bridge_r, tip, top], light),
        ([top, tip, bridge_l], light),
        ([bridge_l, tip, left], side),
        ([right, tip, bridge_r], side),
        ([left, tip, under], dark),
        ([under, tip, right], dark),
    ):
        skin.patch(points, HEAD, SKIN, color)


def _mouth(skin, face):
    wide = 0.023
    points = [(-wide, 0.0605), (-wide * 0.45, 0.0485), (wide * 0.45, 0.0485), (wide, 0.0605), (wide * 0.4, 0.0545), (-wide * 0.4, 0.0545)]
    skin.patch([_front(face, x, h, 0.0030) for x, h in points], HEAD, SKIN, face.lips)
    if face.old:
        for sign in (1, -1):
            fold = [(0.026, 0.078), (0.036, 0.050), (0.039, 0.052), (0.030, 0.079)]
            points = [_front(face, x * sign, h, 0.0022) for x, h in fold]
            skin.patch(points if sign > 0 else points[::-1], HEAD, SKIN, (0.80, 0.70, 0.67))


def _ear(skin, face, sign):
    center = spot(face, 97 * sign, 0.122, 0.006)

    def lean(p):
        return np.array((p[0] + p[1] * 0.35 * sign, p[1] - abs(p[0]) * 0.2, p[2] + p[1] * 0.15))

    size = np.array((0.013, 0.021, 0.030)) * face.size
    skin.ball(center, size, HEAD, SKIN, (0.96, 0.86, 0.83), sides=6, rows=3, turn=lean)


def add_neck(skin, wide=1.0):
    rows = skin.rows([(NECK - 0.045, 0.066, 0.066, 0.012, 3), (NECK + 0.03, 0.052, 0.056, 0.004, 1), (CHIN + 0.045, 0.054, 0.060, -0.008, 3)])
    rings = [ellipse(skin.by_level(8, 6, 4, 3), rx * wide, ry * wide, cy=cy, z=z) for z, rx, ry, cy in rows]

    def weigh(p, _):
        t = min(max((p[2] - NECK + 0.03) / 0.09, 0), 1)
        return {"Chest": 1 - t, "Neck": t}

    skin.loft(rings, weigh, SKIN, (0.93, 0.87, 0.85))
