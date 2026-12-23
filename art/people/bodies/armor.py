"""What a soldier wears over the clothes: a second skin with the bones of the person.

It is a mesh of its own, so that a citizen without armor costs nothing. Each piece is an option, as a cloak is.
"""

import math

import numpy as np

from kit.mesh import FIXED, Skin, ellipse, rgb, smooth
from kit.shade import bake
from kit.weights import KNEE, SHOULDER, skirt, torso

from .clothes import WAIST, sleeve_weights, torso_rows
from .extras import _below
from .head import HEAD, place, spot
from .limbs import ARM_Y, ARM_Z, mirror, round_x
from .people import FACES, SHAPES

# The number of the option is its place in the list. The game reads the same names.
PIECES = ["Helmet", "Leather", "Mail", "Quiver"]
WEARERS = ["Man", "Woman", "OldMan", "OldWoman"]
LEVELS = 4

HIDE, DARK_HIDE, STRAP = rgb("8A5A38"), rgb("6B442B"), rgb("5A3823")
RINGS, DARK_RINGS = rgb("9C958B"), rgb("928B82")
BRONZE, GOLD, PLUME = rgb("B98A3E"), rgb("D9AE5C"), rgb("A8432F")
WOOD, FEATHER = rgb("A67548"), rgb("EFE6D4")


def _shirt(skin, s, low, out, color, flare=0.0):
    """Over the tunic from `low` to the neck, with the same points, so that no cloth comes through."""
    sides = skin.by_level(16, 10, 6, 4)
    upper, _ = torso_rows(s)
    belt = WAIST + s.high_belt - 0.014
    steps = skin.by_level(4, 3, 2, 2)
    rings = []
    for i in range(steps):
        z = low + (belt - low) * i / steps
        rx, ry, cy = _below(s, z)
        wide = out + flare * (1 - i / steps)
        rings.append(ellipse(sides, rx + wide, ry + wide, cy=cy, z=z, power=2.2))
    weigh_low = skirt(WAIST + s.high_belt - 0.03, long=s.hem < KNEE - 0.1)
    rings += [ellipse(sides, rx + out, ry + out, cy=cy, z=z, power=2.3) for z, rx, ry, cy in skin.rows(upper)]
    skin.loft(rings, lambda p, _=None: weigh_low(p), FIXED, color)


def _shoulders(skin, s, end, out, color):
    count = skin.by_level(9, 6, 4, 3)
    rows = [(0.080, 0.056, 0.054), (SHOULDER - 0.022, 0.068, 0.060), (SHOULDER + 0.035, 0.071, 0.066), (end, 0.076, 0.077)]
    for side in "LR":
        rings = [round_x(count, x, ARM_Y - 0.006, ARM_Z - 0.003, ry + out, rz + out) for x, ry, rz in rows]
        skin.loft(mirror(rings, side), sleeve_weights(side), FIXED, color, flip=side == "R")


def _belt(skin, s, out, color=STRAP):
    if skin.level > 2:
        return
    w, z = s.waist, WAIST + s.high_belt
    sides = skin.by_level(16, 10, 6)
    rings = [ellipse(sides, rx * w + out, ry * w + s.belly * 0.5 + out, cy=0.010 - s.belly * 0.5, z=z + up, power=2.2) for up, rx, ry in ((-0.034, 0.142, 0.107), (-0.010, 0.147, 0.111), (0.014, 0.143, 0.109))]
    skin.loft(rings, torso, FIXED, color)
    if skin.level == 0:
        y = 0.010 - s.belly - 0.111 * w - out - 0.007
        plate = [(-0.026, y, z - 0.032), (0.026, y, z - 0.032), (0.026, y, z + 0.012), (-0.026, y, z + 0.012)]
        skin.patch(plate, torso, FIXED, GOLD)


def leather(skin, s):
    """A vest of thick hide, with straps that hang over the hips."""
    out, belt = 0.017, WAIST + s.high_belt
    _shirt(skin, s, belt - 0.075, out, lambda r, i: tuple(c * (0.95 + 0.06 * (i % 2)) for c in HIDE))
    _shoulders(skin, s, SHOULDER + 0.055, 0.012, HIDE)
    _belt(skin, s, out + 0.012)
    if skin.level > 1:
        return
    weigh = skirt(belt - 0.03, long=s.hem < KNEE - 0.1)
    count = skin.by_level(18, 10)
    for i in range(count):
        a, half = math.tau * (i + 0.5) / count, math.tau * 0.44 / count
        rows = []
        for z in (belt - 0.06, belt - 0.15, belt - 0.255):
            rx, ry, cy = _below(s, z)
            rows.append([(math.sin(b) * (rx + 0.022), cy - math.cos(b) * (ry + 0.022), z) for b in (a - half, a + half)])
        light = 0.92 + 0.12 * (i % 2)
        skin.loft(rows, weigh, FIXED, tuple(c * light for c in DARK_HIDE), closed=False)
    if skin.level == 0:
        for z in (1.115, 1.205):  # two seams with knobs of bronze
            for x in (-0.055, 0.0, 0.055):
                y = min(p[1] for p in ellipse(24, *_front_of(s, z, out), z=z) if abs(p[0] - x) < 0.03)
                skin.ball((x, y, z), np.array((0.011, 0.007, 0.011)), torso, FIXED, BRONZE, sides=5, rows=1)


def _front_of(s, z, out):
    upper = sorted(torso_rows(s)[0])
    rx, ry, cy = [float(np.interp(z, [row[0] for row in upper], [row[i] for row in upper])) for i in (1, 2, 3)]
    return rx + out, ry + out, 0.0, cy


def mail(skin, s):
    """A shirt of iron rings to the thighs. The faces have two greys, because rings are too small to draw."""

    def shade(row, side):
        return tuple(c * (0.97 + 0.03 * ((row * 5 + side * 3) % 4) / 3) for c in (RINGS if (row + side) % 2 else DARK_RINGS))

    out, belt = 0.014, WAIST + s.high_belt
    _shirt(skin, s, belt - 0.225, out, shade, flare=0.008)
    _shoulders(skin, s, SHOULDER + min(0.105, s.sleeve - 0.02), 0.010, shade)
    _belt(skin, s, out + 0.012)
    if skin.level < 2:
        # A second layer over the shoulders, with a border of hide.
        sides = skin.by_level(16, 10)
        rows = [(1.215, 0.166, 0.120, 0.014), (1.262, 0.170, 0.114, 0.018), (1.316, 0.158, 0.098, 0.026), (1.358, 0.114, 0.084, 0.022)]
        rings = [ellipse(sides, rx * s.shoulders + 0.024, ry * s.chest + s.bust * 0.55 + 0.024, cy=cy - s.bust * 0.5, z=z, power=2.3) for z, rx, ry, cy in rows]
        skin.loft(rings, torso, FIXED, lambda r, i: HIDE if r == 0 and skin.level == 0 else shade(r, i))


def helmet(skin, face):
    """A round cup of bronze with a guard for the neck, two plates for the cheeks and a small red plume."""
    sides = skin.by_level(16, 10, 6, 4)
    # It is wide enough for short hair. A row is the height, the share of the width, and the last level.
    rows = [(0.166, 1.05, 1), (0.184, 1.05, 3), (0.186, 1.0, 1), (0.222, 0.985, 0), (0.258, 0.88, 3), (0.288, 0.68, 1), (0.308, 0.42, 0), (0.317, 0.14, 3)]
    rings = []
    for height, share in skin.rows(rows):
        turn = [math.tau * i / sides for i in range(sides)]
        # The border is higher over the eyes.
        rings.append([place(face, (math.sin(a) * 0.139 * share, 0.002 - math.cos(a) * 0.152 * share, height + 0.016 * math.cos(a) * (height < 0.2))) for a in turn])
    skin.loft(rings, HEAD, FIXED, lambda r, i: tuple(c * (0.97 + 0.05 * (i % 2)) for c in (GOLD if r < 2 and skin.level < 2 else BRONZE)), end=True)
    count = skin.by_level(9, 6, 4, 3)

    def back(angle, height, out):
        return spot(face, angle, height, out)

    # The back goes down over the hair and then out, over the neck.
    rows = [(0.182, 0.033), (0.110, 0.030), (0.066, 0.034), (0.046, 0.075)]
    guard = []
    for height, out in rows if skin.level < 2 else (rows[0], rows[3]):
        ring = []
        for i in range(count):
            angle = 98 + 164 * i / (count - 1)
            middle = smooth(98, 150, 180 - abs(angle - 180))
            ring.append(back(angle, height + 0.05 * (1 - middle) * (height < 0.1), 0.026 + (out - 0.026) * middle))
        guard.append(ring)
    skin.loft(guard[::-1], HEAD, FIXED, lambda r, i: BRONZE, closed=False)
    if skin.level < 2:
        for sign in (1, -1):
            outline = [(94, 0.180), (54, 0.180), (60, 0.120), (44, 0.066), (56, 0.022), (76, 0.030), (90, 0.090)]
            points = [spot(face, a * sign, h, 0.029 if h > 0.1 else 0.020) for a, h in outline]
            skin.patch(points if sign > 0 else points[::-1], HEAD, FIXED, GOLD)
            skin.patch(points[::-1] if sign > 0 else points, HEAD, FIXED, tuple(c * 0.6 for c in BRONZE))
    if skin.level < 3:
        top = place(face, (0, 0.002, 0.318))
        skin.ball(top, np.array((0.018, 0.018, 0.022)), HEAD, FIXED, GOLD, sides=6, rows=2)
        # Horse hair falls to the back.
        plume = []
        for y, z, size in ((0.004, 0.338, 0.012), (0.030, 0.372, 0.026), (0.085, 0.372, 0.034), (0.150, 0.318, 0.032), (0.180, 0.245, 0.012)):
            sides = skin.by_level(6, 5, 4)
            tilt = 0.4 + y * 6
            plume.append([place(face, (math.sin(a) * size, y + math.cos(a) * size * math.sin(tilt), z + math.cos(a) * size * math.cos(tilt))) for a in (math.tau * i / sides for i in range(sides))])
        skin.loft(plume, HEAD, FIXED, lambda r, i: tuple(c * (0.92 + 0.14 * (i % 2)) for c in PLUME), start=True, end=True)


QUIVER = (np.array((-0.020, 0.205, 1.010)), np.array((-0.150, 0.165, 1.385)))  # its bottom and its mouth, on the back


def quiver(skin, s):
    """On the back, with its mouth behind the right shoulder."""
    chest = lambda *_: {"Chest": 1.0}  # noqa: E731
    low, high = (p + (0, s.belly * 0.2, 0) for p in QUIVER)
    way = (high - low) / np.linalg.norm(high - low)
    side = np.cross((0, 1, 0), way)
    side /= np.linalg.norm(side)
    other = np.cross(way, side)
    sides = skin.by_level(9, 6, 4, 3)

    def ring(at, r):
        return [low + (high - low) * at + (side * math.cos(a) + other * math.sin(a)) * r for a in (math.tau * i / sides for i in range(sides))]

    rows = skin.rows([(0.0, 0.040, 3), (0.10, 0.047, 0), (0.86, 0.054, 0), (0.90, 0.060, 1), (1.0, 0.060, 3)])
    skin.loft([ring(*row) for row in rows], chest, FIXED, lambda r, i: STRAP if r == len(rows) - 2 and skin.level < 2 else HIDE, start=True)
    skin.patch(ring(0.95, 0.052), chest, FIXED, tuple(c * 0.4 for c in STRAP))
    if skin.level < 2:
        for x, y in ((0.0, 0.026), (0.026, -0.004), (-0.024, 0.004), (0.004, -0.028))[: skin.by_level(4, 2)]:
            foot = high + side * x + other * y
            for r, turn in enumerate((0.0, math.pi / 2)):
                flat = side * math.cos(turn) + other * math.sin(turn)
                points = [foot - way * 0.03, foot + flat * 0.022 + way * 0.02, foot + flat * 0.022 + way * 0.085, foot + way * 0.11, foot - flat * 0.022 + way * 0.085, foot - flat * 0.022 + way * 0.02]
                color = PLUME if (r + (x > 0.02)) % 2 else FEATHER
                skin.patch(points, chest, FIXED, color)
                skin.patch(points[::-1], chest, FIXED, color)
        _strap(skin, s)


def _strap(skin, s):
    """A band over the right shoulder and across the breast to the left side."""
    path = []
    for i in range(13):
        a = math.tau * i / 12
        # High at the right shoulder and low at the left side.
        tilt = 0.5 - 0.5 * math.cos(a)
        z = 1.385 - 0.330 * tilt
        rx, ry, _, cy = _front_of(s, min(z, 1.372), 0.044)
        x = -0.088 + (rx + 0.088) * tilt
        path.append(np.array((x, cy - math.sin(a) * ry * (1.0 if z < 1.3 else 0.95), z)))
    rings = [[p - (0, 0, 0.019), p + (0, 0, 0.019)] for p in path]
    skin.loft(rings, torso, FIXED, STRAP, closed=False)


def make_armor(name, level):
    """The pieces of one figure in one mesh. Only the bits of a look show."""
    skin = Skin(level)
    for bit, piece in enumerate(PIECES):
        skin.only(bit)
        if piece == "Helmet":
            helmet(skin, FACES[name])
        else:
            {"Leather": leather, "Mail": mail, "Quiver": quiver}[piece](skin, SHAPES[name])
    skin.only(None)
    bake(skin)
    return skin
