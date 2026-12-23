"""Flat roofs where people live, and the light shade of reeds and palm leaves."""

import math

from . import palette as e
from .outline import corner, rim, surface
from .walls import LEAN

UP = 0.2  # from the top of the walls to the floor of the roof


def flat_roof(part, corners, height, color=e.MUD, parapet=0.42, gaps=(), lean=LEAN, beams="x", inset=None, step=1.2, floor=e.ROOF, ends=True, band=None):
    """A ceiling on palm logs, a floor of mud and a parapet. It all belongs to the part that the game hides."""
    edge = lean * height if inset is None else inset
    bands = [(height + 0.16, band)] if band else ()
    rim(part, corners, height, height + UP + parapet, color, inset=edge, gaps=gaps, step=step, bands=bands)
    for side, low, high in gaps:
        _sill(part, corners, side, low, high, height, edge, color)
    surface(part, corners, height + UP, floor, inset=edge + 0.12)
    low, high = corner(corners, 0, edge + 0.1), corner(corners, 2, edge + 0.1)
    part.face([(low.x, low.y, height + 0.03), (low.x, high.y, height + 0.03), (high.x, high.y, height + 0.03), (high.x, low.y, height + 0.03)], part.pick(e.REED))
    if beams:
        _beams(part, low, high, height, beams, ends)


def _sill(part, corners, side, low, high, height, edge, color):
    """The floor goes on under a gap of the parapet, so the stair reaches it."""
    with part.along(corners[side], corners[(side + 1) % len(corners)]):
        part.box((low + high) / 2, edge + 0.16, height, high - low + 0.02, 0.32, UP + 0.007, color, bevel=0.0)


def _beams(part, low, high, height, way, ends):
    """Palm logs across the room. Their ends look out of the wall."""
    along, across = (high.y - low.y, (low.x, high.x)) if way == "x" else (high.x - low.x, (low.y, high.y))
    count = max(2, round(along / 1.05))
    out = 0.32 if ends else -0.2
    for i in range(count):
        v = (low.y if way == "x" else low.x) + along * (i + 0.5) / count + part.rng.uniform(-0.05, 0.05)
        a, b = across[0] - out - part.rng.uniform(0, 0.08), across[1] + out + part.rng.uniform(0, 0.08)
        z = height + 0.085
        points = ((a, v, z), (b, v, z)) if way == "x" else ((v, a, z), (v, b, z))
        part.rod(*points, 0.085, e.PALM_WOOD, sides=6, end_color=e.REED[1])


def shade(part, x0, y0, x1, y1, z, height=2.0, rise=0.12, posts=True, leaves=True, color=e.MAT):
    """Four poles with a mat of reeds, and palm leaves on it."""
    part_z = z + height
    if posts:
        for x in (x0 + 0.12, x1 - 0.12):
            for y, top in ((y0 + 0.12, part_z), (y1 - 0.12, part_z + rise)):
                part.rod((x, y, z - 0.02), (x + part.rng.uniform(-0.03, 0.03), y, top - 0.02), 0.05, e.PALM_WOOD, sides=5)
        for y, top in ((y0 + 0.12, part_z), (y1 - 0.12, part_z + rise)):
            part.rod((x0 - 0.08, y, top - 0.05), (x1 + 0.08, y, top - 0.05), 0.045, e.PALM_WOOD, sides=5)
    mat(part, x0, y0, x1, y1, part_z, part_z + rise, color)
    if leaves:
        count = max(3, round((x1 - x0) / 0.55))
        for i in range(count):
            x = x0 + (x1 - x0) * (i + 0.5) / count
            with part.placed(x, y1 + 0.1, part_z + rise + 0.14, turn=180 + part.rng.uniform(-9, 9), tilt=-math.degrees(math.atan2(rise, y1 - y0))):
                leaf(part, y1 - y0 + 0.35 + part.rng.uniform(-0.1, 0.15), 0.5, e.DRY_FROND if i % 3 else e.FROND, pieces=2)


def mat(part, x0, y0, x1, y1, z0, z1, color=e.MAT, stripe=0.3):
    """A woven mat with its stripes from front to back, and an uneven edge."""
    count = max(2, round((x1 - x0) / stripe))
    edges = [part.rng.uniform(-0.07, 0.07) for _ in range(count + 1)]
    rows = [[(x0 + (x1 - x0) * i / count, y + (edges[i] if y in (y0, y1) else 0), z0 + (z1 - z0) * (y - y0) / (y1 - y0) - 0.03 * (y not in (y0, y1))) for i in range(count + 1)] for y in (y0, (y0 + y1) / 2, y1)]
    tones = [part.pick(color, 0.05) for _ in range(count)]
    with part.solid():
        part.sheet(rows, lambda _r, i: tones[i], thick=0.05)


def leaf(part, length, wide, color, droop=0.0, pieces=3):
    """A palm leaf that starts at zero and goes to +y. It has a fold in the middle, and both sides show."""
    shade = part.pick(color, 0.05)
    shape = [(0.0, 0.18), (0.3, 1.0), (0.7, 0.8), (1.0, 0.06)] if pieces == 3 else [(0.0, 0.2), (0.45, 1.0), (1.0, 0.08)]
    spine = [(length * t, -droop * t * t, wide / 2 * w) for t, w in shape]
    with part.solid():
        for (y0, z0, w0), (y1, z1, w1) in zip(spine, spine[1:]):
            for side in (-1, 1):
                quad = [(0, y0, z0 + 0.0), (side * w0, y0 + w0 * 0.25, z0 - w0 * 0.32), (side * w1, y1 + w1 * 0.25, z1 - w1 * 0.32), (0, y1, z1)]
                tone = shade if side < 0 else tuple(min(1, v * 1.07) for v in shade)
                part.face(quad[::side], tone)
                part.face([(p[0], p[1], p[2] - 0.012) for p in quad][::-side], tuple(v * 0.8 for v in tone))


def wind_catcher(part, x, y, z, turn=0.0, size=0.9):
    """A slanted hood on the roof that turns the cool north wind into the house, as in the pictures of the tombs."""
    s = size
    with part.placed(x, y, z, turn=turn), part.solid():
        for side in (-1, 1):
            a = [(side * s / 2, s / 2, 0), (side * s / 2, -s / 2, 0), (side * s / 2, -s / 2, s), (side * s / 2, s / 2, s * 0.22)]
            part.face(a[::-side], part.pick(e.LIME, 0.02))
            b = [(side * (s / 2 - 0.12), p[1], p[2]) for p in a]
            part.face(b[::side], part.pick(e.MUD_DARK, 0.02))
            part.face([(side * s / 2, -s / 2, 0), (side * (s / 2 - 0.12), -s / 2, 0), (side * (s / 2 - 0.12), -s / 2, s), (side * s / 2, -s / 2, s)][::-side], e.LIME)
        w = s / 2 + 0.05
        part.face([(-w, -s / 2 - 0.1, s + 0.08), (w, -s / 2 - 0.1, s + 0.08), (w, s / 2 + 0.05, s * 0.27), (-w, s / 2 + 0.05, s * 0.27)], part.pick(e.MUD_PALE, 0.02))
        part.face([(-w, -s / 2 - 0.1, s), (w, -s / 2 - 0.1, s), (w, -s / 2 - 0.1, s + 0.08), (-w, -s / 2 - 0.1, s + 0.08)], e.BLUE)
        part.face([(-w, -s / 2 - 0.1, s), (-w, s / 2 + 0.05, s * 0.2), (w, s / 2 + 0.05, s * 0.2), (w, -s / 2 - 0.1, s)], e.MUD_DARK)
        for side in (-1, 1):
            part.face([(side * w, -s / 2 - 0.1, s), (side * w, s / 2 + 0.05, s * 0.2), (side * w, s / 2 + 0.05, s * 0.27), (side * w, -s / 2 - 0.1, s + 0.08)][::side], e.MUD_PALE)
        part.face([(-w, s / 2 + 0.05, 0), (-w, s / 2 + 0.05, s * 0.27), (w, s / 2 + 0.05, s * 0.27), (w, s / 2 + 0.05, 0)], part.pick(e.LIME, 0.02))
