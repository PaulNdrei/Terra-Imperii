"""What people hold. A tool stands on z with its head up and its blade to -y, and the right hand is at its origin.

A load stands on its origin: in the arms, or on the right shoulder.
"""

import math

import numpy as np

from kit.mesh import FIXED, Skin, ellipse, rgb
from kit.shade import bake

WOOD, DARK, PALE = rgb("A67548"), rgb("6B472D"), rgb("CFA268")
IRON, EDGE = rgb("6E7074"), rgb("B4B8BA")
CLAY, STRAW, GRAIN, SACK = rgb("C4683F"), rgb("CFA44E"), rgb("E2B850"), rgb("CDB180")
BLOCK, BREAD, ROPE, BARK = rgb("DCCDAE"), rgb("C98A45"), rgb("C9B27C"), rgb("7B563B")

FLINT = rgb("8F887C")


class Thing:
    """A small mesh with one bone."""

    def __init__(self, bone):
        self.skin = Skin(0)
        self.bone = lambda *_: {bone: 1.0}

    def loft(self, rings, color, **more):
        self.skin.loft(rings, self.bone, FIXED, color, **more)

    def rod(self, a, b, r, color, sides=6, r2=None):
        a, b = np.asarray(a, float), np.asarray(b, float)
        way = (b - a) / np.linalg.norm(b - a)
        side = np.cross((0, 1, 0) if abs(way[1]) < 0.9 else (1, 0, 0), way)
        side /= np.linalg.norm(side)
        other = np.cross(way, side)
        turn = [math.tau * i / sides for i in range(sides)]
        rings = [[p + (side * math.cos(t) + other * math.sin(t)) * s for t in turn] for p, s in ((a, r), (b, r2 or r))]
        self.loft(rings, color, start=True, end=True, crease=(0, 1))

    def path(self, points, r, color, sides=4):
        for a, b in zip(points, points[1:]):
            self.rod(a, b, r, color, sides)

    def lathe(self, profile, color, sides=9, at=(0, 0, 0), **more):
        rings = [ellipse(sides, r, r, at[0], at[1], at[2] + z) for r, z in profile]
        self.loft(rings, color, **more)

    def plate(self, outline, thick, color, edge=None):
        """A flat piece in the plane of y and z. `edge` is the color of the first side, which is sharp."""
        count = len(outline)
        left = [(thick / 2 * (0.15 if i < 2 and edge else 1), y, z) for i, (y, z) in enumerate(outline)]
        right = [(-x, y, z) for x, y, z in left]
        area = sum(a[1] * b[2] - b[1] * a[2] for a, b in zip(left, left[1:] + left[:1]))
        if area < 0:
            left, right = left[::-1], right[::-1]
        self.skin.patch(left, self.bone, FIXED, color)
        self.skin.patch(right[::-1], self.bone, FIXED, color)
        for i in range(count):
            j = (i + 1) % count
            sharp = edge if edge and (i == 0 if area >= 0 else i == count - 2) else color
            self.skin.patch([left[j], left[i], right[i], right[j]], self.bone, FIXED, sharp)

    def box(self, center, size, color, bevel=0.015):
        x, y, z = center
        a, b, h = (v / 2 for v in size)

        def ring(w, d, height):
            c = bevel
            return [(x + px, y + py, z + height) for px, py in ((-w + c, -d), (w - c, -d), (w, -d + c), (w, d - c), (w - c, d), (-w + c, d), (-w, d - c), (-w, -d + c))]

        c = bevel
        self.loft([ring(a - c, b - c, -h), ring(a, b, -h + c), ring(a, b, h - c), ring(a - c, b - c, h)], color, flat=True, start=True, end=True)


def axe():
    t = Thing("Tool")
    t.rod((0, 0, -0.40), (0, 0, 0.31), 0.016, WOOD, r2=0.014)
    t.plate([(-0.150, 0.330), (-0.165, 0.185), (-0.030, 0.225), (0.040, 0.220), (0.045, 0.285), (-0.030, 0.285)], 0.040, IRON, EDGE)
    return t.skin


def pick():
    t = Thing("Tool")
    t.rod((0, 0, -0.44), (0, 0, 0.36), 0.017, WOOD, r2=0.015)
    t.plate([(-0.300, 0.235), (-0.295, 0.225), (-0.150, 0.290), (0.0, 0.300), (0.150, 0.290), (0.270, 0.230), (0.275, 0.255), (0.150, 0.335), (0.0, 0.350), (-0.150, 0.335)], 0.042, IRON)
    return t.skin


def hammer():
    t = Thing("Tool")
    t.rod((0, 0, -0.10), (0, 0, 0.22), 0.014, WOOD)
    t.box((0, -0.008, 0.20), (0.055, 0.130, 0.060), IRON, 0.012)
    return t.skin


def hoe():
    t = Thing("Tool")
    t.rod((0, 0, -0.50), (0, 0, 0.66), 0.016, WOOD, r2=0.014)
    t.box((0, 0, 0.64), (0.045, 0.050, 0.060), IRON, 0.008)
    blade = [[(-0.030, -0.015, 0.660), (0.030, -0.015, 0.660), (0.030, -0.010, 0.645), (-0.030, -0.010, 0.645)], [(-0.075, -0.190, 0.570), (0.075, -0.190, 0.570), (0.075, -0.188, 0.564), (-0.075, -0.188, 0.564)]]
    t.loft(blade, IRON, flat=True, end=True, flip=True)
    t.loft(blade, IRON, flat=True, end=True)
    return t.skin


def sickle():
    t = Thing("Tool")
    t.rod((0, 0, -0.075), (0, 0, 0.065), 0.016, WOOD)
    inner, outer = [], []
    for i in range(8):
        a = math.radians(-20 + 200 * i / 7)
        wide = 0.046 * math.sin(math.pi * (0.22 + 0.78 * (1 - i / 7) * 0.9))
        y, z = -0.125 + math.cos(a) * 0.125, 0.105 + math.sin(a) * 0.150
        outer.append((y, z))
        inner.append((-0.125 + math.cos(a) * (0.125 - wide), 0.105 + math.sin(a) * (0.150 - wide)))
    for i in range(7):
        t.plate([inner[i + 1], inner[i], outer[i], outer[i + 1]], 0.017, EDGE)
    return t.skin


def stone():
    """A sharp stone in the closed hand, for a person with no axe. Its edge is before the fingers."""
    t = Thing("Tool")
    t.loft([[(x * w, y, z * w) for x, z in ((-0.034, -0.050), (0.030, -0.062), (0.044, 0.006), (0.024, 0.066), (-0.030, 0.052), (-0.046, -0.004))] for y, w in ((0.030, 0.55), (-0.010, 1.0), (-0.060, 0.95), (-0.105, 0.34))], lambda r, i: tuple(c * (0.86 + 0.09 * ((r + i) % 3)) for c in FLINT), flat=True, start=True, end=True)
    return t.skin


def bucket():
    t = Thing("Tool")
    # It hangs to -y, because the fingers of a hand that hangs point down.
    def ring(y, r, sides=9):
        return [(math.sin(a) * r, y, math.cos(a) * r) for a in (math.tau * i / sides for i in range(sides))]

    t.loft([ring(-0.42, 0.100), ring(-0.36, 0.108), ring(-0.17, 0.130)], lambda r, i: PALE if i % 2 else WOOD, start=True, flip=True)
    t.loft([ring(-0.172, 0.118), ring(-0.36, 0.098)], DARK, end=True, flip=True)
    for y, r in ((-0.225, 0.132), (-0.375, 0.115)):
        t.loft([ring(y, r), ring(y + 0.022, r + 0.002)], IRON, flip=True)
    t.path([(0, -0.18, -0.128), (0, -0.05, -0.085), (0, 0.0, -0.035), (0, 0.0, 0.035), (0, -0.05, 0.085), (0, -0.18, 0.128)], 0.008, ROPE)
    return t.skin


def bread():
    t = Thing("Tool")
    t.skin.ball((0, -0.012, 0.0), np.array((0.040, 0.048, 0.098)), t.bone, FIXED, BREAD, sides=7, rows=5)
    return t.skin


def rope():
    """The rope of a well: it hangs down through the hands."""
    t = Thing("Tool")
    for i in range(9):
        z = -0.95 + i * 0.175
        t.rod((0, 0, z), (0, 0, z + 0.175), 0.012, ROPE if i % 2 else rgb("B79E68"), 5)
    return t.skin


AXE_CUT = 0.24


def log():
    t = Thing("Load")
    sides, r = 8, 0.105

    def ring(y, size, cut=0.0):
        # `cut` makes the end slanted, as an axe leaves it. The pale wood faces the head of the person who carries it.
        points = []
        for a in (math.tau * i / sides for i in range(sides)):
            x, z = math.sin(a) * size, -math.cos(a) * size
            points.append((x, y + cut * (0.5 + (0.9 * x + 0.4 * z) / (2 * r)), r + z))
        return points

    t.loft([ring(0.72, r * 0.94), ring(0.25, r), ring(-0.30, r * 0.97), ring(-0.78, r * 1.04, AXE_CUT)], lambda k, i: tuple(c * (0.92 + 0.13 * ((i + k) % 2)) for c in BARK), flat=True)
    for y, size, turned in ((0.72, r * 0.94, True), (-0.78, r * 1.04, False)):
        for share, color in ((1.0, PALE), (0.62, rgb("B4854E")), (0.30, PALE)):
            # Rings nearer than 5 mm flicker from far away.
            out = (1 - share) * (0.0175 if turned else -0.0265)
            points = ring(y + out, size * share, 0.0 if turned else AXE_CUT)
            t.skin.patch(points[::-1] if turned else points, t.bone, FIXED, color)
    t.rod((0.07, -0.35, r + 0.07), (0.12, -0.42, r + 0.13), 0.022, BARK, 5, 0.016)
    return t.skin


def block():
    t = Thing("Load")
    t.box((0, 0, 0.125), (0.40, 0.27, 0.25), BLOCK, 0.022)
    return t.skin


def sack():
    t = Thing("Load")
    rows = [(0.40, 0.030, 0.10), (0.36, 0.105, 0.085), (0.22, 0.158, 0.085), (0.02, 0.150, 0.110), (-0.18, 0.150, 0.075), (-0.32, 0.105, 0.030), (-0.37, 0.045, 0.020)]
    sides = 9
    rings = []
    for y, size, z in rows:
        rings.append([(math.sin(a) * size, y, z - math.cos(a) * size * 0.72) for a in (math.tau * i / sides for i in range(sides))])
    t.loft(rings, lambda r, i: tuple(c * (0.94 + 0.08 * (i % 2)) for c in SACK), start=True, end=True)
    ear = [[(math.sin(a) * s, y, 0.02 - math.cos(a) * s) for a in (math.tau * i / 6 for i in range(6))] for y, s in ((-0.35, 0.030), (-0.375, 0.024), (-0.43, 0.050))]
    t.loft(ear, SACK, end=True)
    return t.skin


def _basket(t):
    profile = [(0.135, 0.0), (0.165, 0.07), (0.190, 0.165), (0.198, 0.185), (0.180, 0.185), (0.170, 0.150)]
    t.lathe(profile, lambda r, i: tuple(c * (0.86 + 0.18 * ((r + i) % 2)) for c in STRAW), 11, start=True, crease=(3, 4))


def basket():
    """With grain."""
    t = Thing("Load")
    _basket(t)
    t.lathe([(0.172, 0.150), (0.120, 0.195), (0.045, 0.225)], GRAIN, 9, end=True)
    return t.skin


def bread_basket():
    t = Thing("Load")
    _basket(t)
    t.lathe([(0.172, 0.140), (0.05, 0.150)], rgb("EFE3C8"), 9, end=True)
    for x, y, z, turn in ((-0.07, -0.05, 0.185, 0.3), (0.07, -0.06, 0.185, -0.5), (0.0, 0.07, 0.190, 1.4), (0.01, -0.01, 0.235, 0.9)):
        def lean(p, turn=turn):
            return np.array((p[0] * math.cos(turn) - p[1] * math.sin(turn), p[0] * math.sin(turn) + p[1] * math.cos(turn), p[2]))

        t.skin.ball((x, y, z), np.array((0.095, 0.058, 0.045)), t.bone, FIXED, BREAD, sides=7, rows=3, turn=lean)
    return t.skin


def amphora():
    """A jar with water, wine or oil."""
    t = Thing("Load")
    t.lathe([(0.045, 0.0), (0.055, 0.02), (0.130, 0.17), (0.155, 0.30), (0.130, 0.40), (0.060, 0.455), (0.048, 0.52), (0.070, 0.545), (0.045, 0.545), (0.040, 0.50)], CLAY, 10, start=True, end=True, crease=(6, 7, 8))
    t.lathe([(0.1565, 0.275), (0.1575, 0.325)], rgb("8F4133"), 10)
    for sign in (1, -1):
        t.path([(0.050 * sign, 0, 0.515), (0.115 * sign, 0, 0.500), (0.125 * sign, 0, 0.400)], 0.012, CLAY)
    return t.skin


TOOLS = {"Axe": axe, "Pick": pick, "Hammer": hammer, "Hoe": hoe, "Sickle": sickle, "Bucket": bucket, "Bread": bread, "Rope": rope, "Stone": stone}
LOADS = {"Log": log, "Sack": sack, "Amphora": amphora, "Block": block, "Basket": basket, "BreadBasket": bread_basket}
SHOULDER = ("Log", "Sack", "Amphora")


def make_thing(name):
    skin = (TOOLS | LOADS)[name]()
    bake(skin)
    return skin
