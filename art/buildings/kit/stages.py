"""The three steps of a building site. They are the same for each building, in the size of its walls."""

from . import furniture, palette as c, props


def site(model, x0, y0, x1, y1, height, rise=None):
    """Draws Stage1 to Stage3 for walls from (x0, y0) to (x1, y1)."""
    rise = rise or min(2.4, (y1 - y0) * 0.24)
    _foundation(model.stages[0], x0, y0, x1, y1)
    for part, share in ((model.stages[1], 0.5), (model.stages[2], 1.0)):
        _footing(part, x0, y0, x1, y1)
        _walls(part, x0, y0, x1, y1, height * share, ragged=share < 1)
    _scaffold(model.stages[1], x0, y0, x1, y1, height * 0.5)
    _frame(model.stages[2], x0, y0, x1, y1, height, rise)


def _sides(x0, y0, x1, y1):
    return [((x0, y0), (x1, y0)), ((x1, y0), (x1, y1)), ((x1, y1), (x0, y1)), ((x0, y1), (x0, y0))]


def _foundation(part, x0, y0, x1, y1):
    """A dug ditch with the first stones, stakes with ropes, and the first material."""
    corners = [(x0 - 0.7, y0 - 0.7), ((x0 + x1) / 2, y0 - 1.0), (x1 + 0.7, y0 - 0.7), (x1 + 0.9, (y0 + y1) / 2), (x1 + 0.7, y1 + 0.7), ((x0 + x1) / 2, y1 + 0.9), (x0 - 0.7, y1 + 0.7), (x0 - 0.9, (y0 + y1) / 2)]
    furniture.ground(part, corners, 0.03)
    r = part.rng
    for n, (a, b) in enumerate(_sides(x0, y0, x1, y1)):
        length = abs(b[0] - a[0]) + abs(b[1] - a[1])
        count = round(length / 0.85)
        with part.along(a, b):
            for i in range(count):
                if n == 0 and abs(i - count / 2) < 1 or r.random() < (0.12 if n < 2 else 0.4):
                    continue
                part.box((i + 0.5) * length / count, 0.2, 0, length / count - 0.05, 0.42, r.uniform(0.2, 0.32), c.STONE, bevel=0.045, jitter=0.02)
            part.beam((-0.5, -0.45, 0.62), (length + 0.5, -0.45, 0.62), 0.02, 0.02, c.LINEN, ends=False)
    for x in (x0 - 0.45, x1 + 0.45):
        for y in (y0 - 0.45, y1 + 0.45):
            part.box(x, y, 0, 0.09, 0.09, 0.85, c.PALE_WOOD, bevel=0.0, taper=0.8)
    _material(part, x0, y0, x1, y1)


def _material(part, x0, y0, x1, y1):
    """Goods that wait inside the walls."""
    x, y = (x0 + x1) / 2, (y0 + y1) / 2
    props.plank_pile(part, x - (x1 - x0) * 0.2, y, 0.02, length=min(2.6, (y1 - y0) * 0.5), rows=3, turn=6)
    for i in range(6):
        part.box(x + (x1 - x0) * 0.2 + (i % 3) * 0.42 - 0.4, y + (i // 3) * 0.04, 0.03 + (i // 3) * 0.3, 0.38, 0.5, 0.29, c.STONE, bevel=0.03, jitter=0.03)
    part.lump(x + (x1 - x0) * 0.16, y - (y1 - y0) * 0.25, 0, (1.3, 1.0, 0.42), c.EARTH[1], sides=8, rough=0.1)


def _footing(part, x0, y0, x1, y1):
    w, d = x1 - x0, y1 - y0
    part.box((x0 + x1) / 2, (y0 + y1) / 2, 0, w + 0.24, d + 0.24, 0.2, c.STONE[1], bevel=0.05)


def _walls(part, x0, y0, x1, y1, height, ragged, thick=0.32):
    """Brick courses. A ragged wall ends in steps, because the work goes on."""
    r = part.rng
    for n, (a, b) in enumerate(_sides(x0, y0, x1, y1)):
        length = abs(b[0] - a[0]) + abs(b[1] - a[1])
        count = max(3, round(length / 1.15))
        wide = length / count
        with part.along(a, b):
            for i in range(count):
                if n == 0 and i == count // 2:
                    continue
                tall = height * (r.uniform(0.68, 1.12) if ragged else 1.0) - 0.2
                level, rows = 0.2, 4 if ragged else 7
                for row in range(rows):
                    step = tall / rows
                    x, w = (i + 0.5) * wide, wide - 0.012
                    part.box(x, thick / 2, level, w, thick - (row % 2) * 0.03, step - 0.012, c.STONE if row % 3 == 0 else c.BRICK, bevel=0.0)
                    level += step


def _scaffold(part, x0, y0, x1, y1, height):
    """Poles and a walking board on the front and on the right."""
    for a, b in _sides(x0, y0, x1, y1)[:2]:
        length = abs(b[0] - a[0]) + abs(b[1] - a[1])
        count = max(2, round(length / 2.2))
        with part.along(a, b):
            for i in range(count + 1):
                x = length * i / count
                part.rod((x, -1.15, 0), (x + 0.05, -1.12, height + 1.5), 0.055, c.PALE_WOOD, sides=5)
                part.beam((x, -1.3, height + 0.1), (x, 0.25, height + 0.1), 0.08, 0.08, c.WOOD)
                if i < count:
                    part.beam((x, -1.2, 0.2), (x + length / count, -1.2, height + 0.9), 0.05, 0.05, c.WOOD, ends=False)
            for i, y in enumerate((-1.0, -0.72, -0.44)):
                part.box(length / 2 + (i - 1) * 0.1, y, height + 0.14, length + 0.5, 0.25, 0.05, c.PALE_WOOD, bevel=0.0, bottom=True)
            part.beam((-0.2, -1.17, height + 1.05), (length + 0.2, -1.17, height + 1.05), 0.06, 0.06, c.PALE_WOOD)
    furniture.ladder(part, (x0 + 0.9, y0 - 2.0, 0), (x0 + 0.9, y0 - 1.1, height + 0.6))
    _material(part, x0, y0, x1, y1)


def _frame(part, x0, y0, x1, y1, height, rise):
    """The wood of the roof before its tiles: trusses, a ridge and long battens."""
    middle, half = (y0 + y1) / 2, (y1 - y0) / 2 + 0.35
    count = max(2, round((x1 - x0) / 1.7))
    for i in range(count + 1):
        x = x0 + 0.12 + (x1 - x0 - 0.24) * i / count
        low, top = height + 0.02 - 0.35 * rise / half, height + rise
        part.beam((x, y0 - 0.2, height + 0.08), (x, y1 + 0.2, height + 0.08), 0.13, 0.16, c.WOOD)
        part.beam((x, middle, height + 0.1), (x, middle, top - 0.05), 0.13, 0.13, c.WOOD)
        for side in (-1, 1):
            part.beam((x, middle + side * half, low + 0.1), (x, middle, top + 0.05), 0.11, 0.15, c.PALE_WOOD)
    part.beam((x0 - 0.3, middle, height + rise + 0.1), (x1 + 0.3, middle, height + rise + 0.1), 0.13, 0.16, c.WOOD)
    for side in (-1, 1):
        for t in (0.25, 0.6):
            y, z = middle + side * half * (1 - t), height - 0.15 + (rise + 0.2) * t + 0.22
            part.beam((x0 - 0.3, y, z), (x1 + 0.3, y, z), 0.08, 0.07, c.PALE_WOOD)
    furniture.ladder(part, (x1 - 0.9, y0 - 1.5, 0), (x1 - 0.9, y0 - 0.3, height + 0.5), steps=10)
