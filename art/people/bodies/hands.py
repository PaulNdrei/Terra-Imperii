"""A hand of near: a palm, four fingers with two joints and a thumb. `Pose.curl` closes it."""

import math

import numpy as np

from kit.mesh import SKIN
from kit.skeleton import INDEX, REST, THUMB_END, THUMB_WAY

WRIST, Y, Z = REST[INDEX["HandL"]]
KNUCKLE, _, KNUCKLE_Z = REST[INDEX["FingersL"]]
JOINT = REST[INDEX["TipsL"]][0]
THUMB = REST[INDEX["ThumbL"]]
# From the thumb to the little finger: place across the palm, start, length after the second joint, thickness.
FINGERS = [(-0.0310, -0.003, 0.034, 0.0106), (-0.0100, 0.001, 0.040, 0.0111), (0.0110, -0.001, 0.036, 0.0105), (0.0305, -0.008, 0.024, 0.0090)]
NAIL = (1.0, 0.88, 0.84)


def tube(sides, center, way, up, wide, high):
    """A ring around a direction. It has a flat side at the back of the hand."""
    way = np.asarray(way, float) / np.linalg.norm(way)
    across = np.cross(up, way)
    across /= np.linalg.norm(across)
    up = np.cross(way, across)
    turn = [math.pi / 2 + math.pi / sides + math.tau * i / sides for i in range(sides)]
    return [np.asarray(center) + across * math.cos(a) * wide + up * math.sin(a) * high for a in turn]


def add_hand(skin, side, wide):
    sign = 1 if side == "L" else -1
    hand, fingers, tips, thumb = (bone + side for bone in ("Hand", "Fingers", "Tips", "Thumb"))

    def loft(rings, bones, color=(1, 1, 1), **more):
        placed = [[((p[0]) * sign, Y + (p[1] - Y) * wide, Z + (p[2] - Z) * wide) for p in ring] for ring in rings]
        skin.loft(placed, lambda _, row: bones[row], SKIN, color, flip=side == "R", **more)

    # The palm is thick at the thumb and thin at the little finger.
    palm = []
    for x, y, half, high, dz in ((-0.010, 0.0045, 0.024, 0.019, 0), (0.001, 0.0045, 0.0300, 0.0245, 0), (0.026, -0.003, 0.0365, 0.0205, -0.001), (0.064, -0.001, 0.0425, 0.0165, -0.003), (0.088, 0.0, 0.0400, 0.0098, -0.0052)):
        ring = []
        for i in range(8):
            a = math.tau * i / 8
            thick = high * (1 + 0.12 * math.cos(a) * (x > 0.01))
            ring.append((WRIST + x, Y + y - math.cos(a) * half, Z + dz - math.sin(a) * thick))
        palm.append(ring)
    loft(palm, [{hand: 1}] * 5, end=True)

    for across, start, end, r in FINGERS:
        y, z = Y + across, KNUCKLE_Z + 0.001
        out, up = np.array((1.0, 0, 0)), np.array((0, 0, 1.0))
        bent = np.array((math.cos(math.radians(32)), 0, -math.sin(math.radians(32))))
        last = np.array((JOINT + end * 0.48, y, z - 0.001))
        rings = [
            tube(6, (KNUCKLE + start - 0.010, y, z - 0.004), out, up, r * 0.98, r * 0.98),
            tube(6, (KNUCKLE + start + 0.012, y, z), out, up, r, r * 1.04),
            tube(6, (JOINT - 0.010, y, z), out, up, r * 0.94, r * 0.94),
            tube(6, (JOINT, y, z + 0.0015), out, up, r * 1.02, r * 1.04),
            tube(6, (JOINT + 0.010, y, z), out, up, r * 0.93, r * 0.92),
            tube(6, last, out + bent, up, r * 0.92, r * 0.90),
            tube(6, last + bent * end * 0.42, bent, up, r * 0.80, r * 0.74),
            tube(6, last + bent * end * 0.60, bent, up, r * 0.42, r * 0.38),
        ]
        bones = [{hand: 1}, {hand: 0.35, fingers: 0.65}, {fingers: 0.92, tips: 0.08}, {fingers: 0.5, tips: 0.5}, {fingers: 0.08, tips: 0.92}, *[{tips: 1}] * 3]
        loft(rings, bones, end=True)
        _nail(skin, last + bent * end * 0.24, bent, r, tips, sign, wide)

    # The thumb is a little bent, and its nail looks up.
    way, up = THUMB_WAY, np.array((0.25, 0.0, 1.0))
    turned = THUMB_END
    middle = THUMB + way * 0.041
    end = middle + turned * 0.036
    rings = [
        tube(6, THUMB - way * 0.012, way, up, 0.0150, 0.0145),
        tube(6, THUMB + way * 0.016, way, up, 0.0140, 0.0135),
        tube(6, middle, way + turned, up, 0.0125, 0.0120),
        tube(6, middle + turned * 0.020, turned, up, 0.0122, 0.0108),
        tube(6, end, turned, up, 0.0095, 0.0082),
        tube(6, end + turned * 0.006, turned, up, 0.0050, 0.0042),
    ]
    loft(rings, [{hand: 0.8, thumb: 0.2}, {hand: 0.25, thumb: 0.75}, *[{thumb: 1}] * 4], end=True)
    _nail(skin, middle + turned * 0.021, turned, 0.0125, thumb, sign, wide, up)


def _nail(skin, center, way, r, bone, sign, wide, up=(0, 0, 1.0)):
    way = way / np.linalg.norm(way)
    across = np.cross(up, way)
    across /= np.linalg.norm(across)
    top = np.cross(way, across)
    points = [(0.95, -0.36, 0.72), (0.95, 0.36, 0.72), (0.0, 0.44, 0.81), (0.0, -0.44, 0.81)]
    placed = [center + way * a * r + across * b * r + top * h * r for a, b, h in points]
    placed = [(p[0] * sign, Y + (p[1] - Y) * wide, Z + (p[2] - Z) * wide) for p in placed]
    skin.patch(placed if sign > 0 else placed[::-1], lambda _: {bone: 1}, SKIN, NAIL)
