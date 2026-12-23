"""A hand of near: a palm, four fingers with joints and a thumb. `Pose.curl` closes it."""

import math

import numpy as np

from kit.mesh import SKIN
from kit.skeleton import INDEX, REST, THUMB_END, THUMB_WAY
from kit.weights import WRIST, arm

_, Y, Z = REST[INDEX["HandL"]]
KNUCKLE, _, KNUCKLE_Z = REST[INDEX["FingersL"]]
JOINT = REST[INDEX["TipsL"]][0]
THUMB = REST[INDEX["ThumbL"]]
# From the thumb to the little finger: place across the palm, start, length after the second joint, thickness.
FINGERS = [(-0.0310, -0.003, 0.036, 0.0106), (-0.0100, 0.001, 0.042, 0.0111), (0.0110, -0.001, 0.038, 0.0105), (0.0305, -0.008, 0.026, 0.0090)]
NAIL = (1.0, 0.88, 0.84)
BEND = math.radians(38)  # of the last part of a finger, always


def tube(sides, center, way, up, wide, high):
    """A ring around a direction. It has a flat side at the back of the hand."""
    way = np.asarray(way, float) / np.linalg.norm(way)
    across = np.cross(up, way)
    across /= np.linalg.norm(across)
    up = np.cross(way, across)
    turn = [math.pi / 2 + math.pi / sides + math.tau * i / sides for i in range(sides)]
    return [np.asarray(center) + across * math.cos(a) * wide + up * math.sin(a) * high for a in turn]


def _knuckles():
    """The first ring of each finger. The palm ends in the same points, so the skin goes on without an edge."""
    out, up = (1.0, 0, 0), (0, 0, 1.0)
    return [tube(6, (KNUCKLE + start - 0.004, Y + across, KNUCKLE_Z + 0.001), out, up, r, r * 1.06) for across, start, _, r in FINGERS]


def _palm(wrist, knuckles):
    """Rings of 18 points: the side of the first finger, under the hand, the other side, and over the hand."""
    # A ring of a finger is: over at the thumb side, side, under, under, the other side, over.
    by = [sorted(ring, key=lambda p: p[1]) for ring in knuckles]
    low = [sorted(ring[1:3], key=lambda p: p[2])[0] for ring in by], [sorted(ring[3:5], key=lambda p: p[2])[0] for ring in by]
    high = [sorted(ring[1:3], key=lambda p: p[2])[1] for ring in by], [sorted(ring[3:5], key=lambda p: p[2])[1] for ring in by]
    under = [p for pair in zip(*low) for p in pair]
    over = [p for pair in zip(*high) for p in pair]
    end = [by[0][0], *under, by[3][5], *over[::-1]]
    # The arm has 9 sides. The points between them lie on its edges.
    first = [p for a, b in zip(wrist, [*wrist[1:], wrist[0]]) for p in (a, (np.asarray(a) + b) / 2)]
    rings = [first]
    for x, y, half, top, bottom, dz, like_end in ((0.028, -0.004, 0.0360, 0.0180, 0.0225, -0.0010, 0.0), (0.062, -0.001, 0.0410, 0.0140, 0.0175, -0.0035, 0.35)):
        ring = []
        for i, last in enumerate(end):
            a = math.tau * i / 18
            thick = bottom * (1 + 0.15 * math.cos(a)) if math.sin(a) > 0 else top
            round_one = np.array((WRIST + x, Y + y - math.cos(a) * half, Z + dz - math.sin(a) * thick))
            ring.append(round_one * (1 - like_end) + np.array((WRIST + x, last[1], last[2])) * like_end)
        rings.append(ring)
    return [*rings, end]


def add_hand(skin, side, wide, wrist):
    """`wrist` is the last ring of the arm. The hand begins with the same points and the same bones."""
    sign = 1 if side == "L" else -1
    hand, fingers, tips, thumb = (bone + side for bone in ("Hand", "Fingers", "Tips", "Thumb"))
    begin = len(skin.points)

    def widen(p):
        return np.array((p[0], Y + (p[1] - Y) * wide, Z + (p[2] - Z) * wide))

    def loft(rings, bones, **more):
        placed = [[p * (sign, 1, 1) for p in ring] for ring in rings]
        skin.loft(placed, lambda p, row: bones[row] if bones[row] else arm(side)(p), SKIN, flip=side == "R", **more)

    knuckles = [[widen(p) for p in ring] for ring in _knuckles()]
    wrist = [np.asarray(p, float) * (sign, 1, 1) for p in wrist]
    palm = _palm(wrist, _knuckles())
    palm = [palm[0], *[[widen(p) for p in ring] for ring in palm[1:]]]
    half = {hand: 0.5, fingers: 0.5}
    loft(palm, [None, {hand: 1}, {hand: 1}, half])

    out, up = np.array((1.0, 0, 0)), np.array((0, 0, 1.0))
    bent = np.array((math.cos(BEND), 0, -math.sin(BEND)))
    for (across, start, end, r), first in zip(FINGERS, knuckles):
        y, z = Y + across, KNUCKLE_Z + 0.001
        last = np.array((JOINT + end * 0.52, y, z - 0.001))
        # No ring is at the joint itself, so a closed finger is round there and lies on the handle.
        rings = [
            tube(6, (KNUCKLE + start + 0.014, y, z), out, up, r * 0.99, r),
            tube(6, (JOINT - 0.012, y, z), out, up, r * 0.96, r * 0.97),
            tube(6, (JOINT + 0.010, y, z), out, up, r * 0.95, r * 0.95),
            tube(6, last, out + bent, up, r * 0.92, r * 0.90),
            tube(6, last + bent * end * 0.42, bent, up, r * 0.80, r * 0.74),
            tube(6, last + bent * end * 0.60, bent, up, r * 0.42, r * 0.38),
        ]
        bones = [half, {hand: 0.1, fingers: 0.9}, {fingers: 1}, *[{tips: 1}] * 4]
        loft([first, *[[widen(p) for p in ring] for ring in rings]], bones, end=True)
        _nail(skin, last + bent * end * 0.24, bent, r, tips, sign, widen)
    _webs(skin, knuckles, half, sign)

    # The thumb is a little bent, and its nail looks up.
    way, up = THUMB_WAY, np.array((0.25, 0.0, 1.0))
    middle = THUMB + way * 0.046
    end = middle + THUMB_END * 0.035
    rings = [
        tube(6, THUMB - way * 0.012, way, up, 0.0150, 0.0145),
        tube(6, THUMB + way * 0.018, way, up, 0.0140, 0.0135),
        tube(6, middle, way + THUMB_END, up, 0.0125, 0.0120),
        tube(6, middle + THUMB_END * 0.022, THUMB_END, up, 0.0122, 0.0108),
        tube(6, end, THUMB_END, up, 0.0095, 0.0082),
        tube(6, end + THUMB_END * 0.006, THUMB_END, up, 0.0050, 0.0042),
    ]
    loft([[widen(p) for p in ring] for ring in rings], [{hand: 0.8, thumb: 0.2}, {hand: 0.25, thumb: 0.75}, *[{thumb: 1}] * 4], end=True)
    _nail(skin, middle + THUMB_END * 0.023, THUMB_END, 0.0125, thumb, sign, widen, up)
    skin.weld(begin)


def _webs(skin, knuckles, bones, sign):
    """The skin between two fingers."""
    for one, two in zip(knuckles, knuckles[1:]):
        a, b = sorted(one, key=lambda p: p[1])[3:], sorted(two, key=lambda p: p[1])[:3]
        a, b = [sorted(side, key=lambda p: -p[2]) for side in (a, b)]
        for k in (0, 1):
            quad = [p * (sign, 1, 1) for p in (a[k], a[k + 1], b[k + 1], b[k])]
            skin.patch(quad if sign > 0 else quad[::-1], lambda _: bones, SKIN)


def _nail(skin, center, way, r, bone, sign, widen, up=(0, 0, 1.0)):
    way = way / np.linalg.norm(way)
    across = np.cross(up, way)
    across /= np.linalg.norm(across)
    top = np.cross(way, across)
    points = [(0.95, -0.36, 0.72), (0.95, 0.36, 0.72), (0.0, 0.44, 0.81), (0.0, -0.44, 0.81)]
    placed = [widen(center + way * a * r + across * b * r + top * h * r) * (sign, 1, 1) for a, b, h in points]
    skin.patch(placed if sign > 0 else placed[::-1], lambda _: {bone: 1}, SKIN, NAIL)
