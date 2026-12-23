"""The round silo for grain: people fill it from the top and take the grain out at a small door."""

import math

from kit.mesh import Part

from . import goods, palette as e


def base(part: Part, x, y, r=1.3, h=1.9, turn=0.0, band=e.LIME, bricks=False, share=1.0, door=True, sides=14):
    """The wall of a silo. It is open at the top, and the dome closes it."""
    thick, tall = 0.24, h * share
    color = e.BRICKS if bricks else e.MUD
    with part.placed(x, y, 0, turn=turn):
        rows = max(2, round(tall / 0.5))
        outer = [(r * (1.02 - 0.05 * i / rows), tall * i / rows) for i in range(rows + 1)]
        tones = [part.pick(color, 0.03) for _ in range(rows * sides)]
        part.lathe(0, 0, 0, outer, lambda i, s: tones[(i * sides + s) % len(tones)], sides=sides, top=False, smooth=not bricks)
        top = outer[-1][0]
        part.lathe(0, 0, 0, [(top, tall), (top - thick, tall + 0.001), (top - thick, 0.05)], e.CUT if not bricks else e.BRICKS[2], sides=sides, top=False, smooth=False)
        if band and not bricks:
            part.lathe(0, 0, 0, [(top + 0.03, tall - 0.24), (top + 0.045, tall - 0.2), (top + 0.04, tall - 0.06), (top + 0.01, tall - 0.03)], band, sides=sides, top=False, smooth=False)
        if door:
            # A small door that slides up, with its frame of lime.
            y = -r * 1.02
            part.box(0, y + 0.08, 0, 0.86, 0.34, 0.92, e.LIME, bevel=0.03)
            part.box(0, y - 0.03, 0.2, 0.5, 0.16, 0.5, e.RED, bevel=0.0, bottom=True)
            part.box(0, y - 0.09, 0.38, 0.3, 0.1, 0.07, e.WOOD, bevel=0.0, bottom=True)


def dome(part, x, y, r=1.3, h=1.9, rise=1.25, lid=e.RED, sides=14):
    """The top of the silo with its hole and a lid. The game hides it, and the grain shows."""
    top = r * 0.97
    arch = [(top * math.cos(math.pi / 2 * t * 0.93), h - 0.02 + rise * math.sin(math.pi / 2 * t)) for t in (0, 0.25, 0.5, 0.75, 1.0)]
    part.lathe(x, y, 0, [(top + 0.05, h - 0.05), (top + 0.05, h + 0.05), *arch[1:]], e.MUD_PALE, sides=sides)
    peak = h + rise
    part.lathe(x, y, peak - 0.1, [(0.33, 0), (0.33, 0.13), (0.27, 0.18)], e.LIME, sides=10, smooth=False)
    part.lathe(x, y, peak + 0.07, [(0.24, 0), (0.24, 0.07), (0.07, 0.11), (0.06, 0.2)], lid, sides=8, smooth=False)


def grain(part, x, y, r=1.3, level=1.5, color=None):
    part.lathe(x, y, level, [(r * 0.8, 0), (r * 0.5, 0.12), (r * 0.12, 0.26)], color or e.GRAIN, sides=12, wobble=0.02)
    goods.bowl(part, x + r * 0.35, y - r * 0.2, level + 0.13, 0.24, fill=e.GRAIN[0])
