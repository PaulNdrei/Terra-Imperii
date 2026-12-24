"""A footbridge of logs and boards on piles, 2.2 m wide.

It has pieces and no fixed size, because a river has any width. A span goes from y = 0 to y = -4, a ramp from y = 0 to
y = -2, and z = 0 is the floor. The game stretches them along the bridge and bends them (`BridgeView.cs`). The piles are
also the posts of the rail, and they are long enough for the deepest river.
"""

from kit import bake, palette as c
from kit.settle import settle

SPAN, RAMP = 4.0, 2.0
SIDE = 1.09  # from the middle to a post
DEEP = -4.6
RAIL = 0.94
ROPE = c.STRAW


def build(m):
    for n in range(1, 3):
        _piles(m.piece(f"Piles{n}"))
        _cap(m.piece(f"Cap{n}"), n)
    _beams(m.piece("Beams"))
    for n in range(1, 4):
        _floor(m.piece(f"Floor{n}"), SPAN, 15)
        _rail(m.piece(f"Rail{n}"), SPAN)
    _floor(m.piece("RampFloor"), RAMP, 7)
    _rail(m.piece("RampRail"), RAMP)
    _heads(m.piece("Heads"))
    m.finish = lambda: _finish(m)


def _finish(m):
    # The river is far below, so the ground gives no shadow. The pieces of one span shade each other.
    for part in m.pieces.values():
        settle(part)
    span = bake.tree_of([m.pieces[name] for name in ("Piles1", "Cap1", "Beams", "Floor1", "Rail1")], SPAN)
    for part in m.pieces.values():
        bake.paint(part, span, span, ground=-9.0, loop=SPAN)


def _post(part, side, low, top, lean, foot=0.0):
    """One round log. It stands not quite upright, as a log does."""
    r = part.rng
    at = (side * SIDE + lean, r.uniform(-0.02, 0.02), top)
    part.rod((side * (SIDE + foot), 0, low), at, 0.13, c.DARK_WOOD, sides=8, end_color=c.PALE_WOOD, radius_b=0.105)


def _rope(part, x, y, z, radius=0.125):
    part.lathe(x, y, z - 0.05, [(radius, 0), (radius + 0.018, 0.05), (radius, 0.1)], ROPE, sides=8, bottom=True)


def _piles(part):
    """The two posts alone, because people hit them down into the river before the rest comes."""
    r = part.rng
    for side in (-1, 1):
        _post(part, side, DEEP, RAIL + r.uniform(0.1, 0.22), r.uniform(-0.03, 0.03), foot=0.42)


def _cap(part, n):
    """The beam across carries the logs. A short one on each side holds it, high enough to stay out of the water."""
    for side in (-1, 1):
        _rope(part, side * (SIDE + 0.03), 0, -0.37, 0.135)
        part.rod((side * (SIDE + 0.09), 0, -0.98), (side * 0.5, 0, -0.42), 0.06, c.DARK_WOOD, sides=6)
    part.rod((-SIDE - 0.36, 0.0, -0.40), (SIDE + 0.36, 0.0, -0.38 - 0.02 * n), 0.115, c.WOOD, sides=8, end_color=c.PALE_WOOD)


def _beams(part):
    """The logs below the floor, in short parts: the game bends only the points of a mesh, and the floor bends at a ramp."""
    count = 8
    for i, x in enumerate((-0.68, 0.02, 0.7)):
        thick = 0.105 + 0.008 * (i % 2)
        points = [(x + 0.03 * (1 - i) * n / count, -SPAN * n / count, -0.19) for n in range(count + 1)]
        for a, b in zip(points, points[1:]):
            part.rod(a, b, thick, c.WOOD, sides=7)


def _floor(part, length, count):
    """Boards with a little air between them. No two have the same length."""
    r = part.rng
    step = length / count
    for i in range(count):
        y = -(i + 0.5) * step
        # The posts stand at both ends and at the middle of a span.
        near = min(abs(y + post) for post in (0.0, length / 2, length)) < 0.26
        half = 0.93 if near else 1.04
        left, right = half + r.uniform(-0.05, 0.03), half + r.uniform(-0.05, 0.03)
        with part.placed((right - left) / 2, y, -0.055 + r.uniform(0, 0.012), turn=r.uniform(-0.9, 0.9)):
            part.box(0, 0, 0, left + right, step - 0.022, 0.065, c.PALE_WOOD if r.random() < 0.3 else c.WOOD, bevel=0.0, bottom=True)


def _rail(part, length):
    """Thin trunks between the posts. They bend and sag a little, but they meet at the posts."""
    r = part.rng
    middle = -length / 2
    for side in (-1, 1):
        x = side * SIDE
        lean = side * r.uniform(0.0, 0.05)
        post = (x + lean, middle + r.uniform(-0.05, 0.05), RAIL + r.uniform(0.03, 0.1))
        if length == SPAN:
            part.rod((x, middle, -0.34), post, 0.07, c.DARK_WOOD, sides=7, end_color=c.PALE_WOOD)
        for high, radius in ((RAIL - 0.08, 0.052), (RAIL * 0.48, 0.042)):
            bend = (x + lean * 0.8, middle, high + r.uniform(-0.06, 0.02))
            quarter = [
                ((x + bend[0]) / 2 + r.uniform(-0.03, 0.03), middle * k, (high + bend[2]) / 2 + r.uniform(-0.035, 0.03))
                for k in (0.5, 1.5)
            ]
            line = [(x, 0.0, high), quarter[0], bend, quarter[1], (x, -length, high)]
            for a, b in zip(line, line[1:]):
                part.rod(a, b, radius, c.WOOD, sides=6)
        _rope(part, x, -0.02, RAIL - 0.08, 0.122)


def _heads(part):
    """The first posts, on the bank, with some stones that hold them."""
    r = part.rng
    for side in (-1, 1):
        _post(part, side, -1.1, RAIL + r.uniform(0.12, 0.2), r.uniform(-0.03, 0.03))
        for _ in range(3):
            size = r.uniform(0.22, 0.42)
            part.lump(side * (SIDE + r.uniform(0.05, 0.4)), r.uniform(-0.45, 0.25), -0.1, (size, size * 0.9, size * 0.7), c.STONE, sides=6, small=True)
