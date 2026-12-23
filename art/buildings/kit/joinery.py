"""Doors, windows, shutters and frames. All are drawn in the frame of a wall: -y looks out."""

import math

from . import palette as c


def planks(part, low, high, z, h, y, thick, color, count=4, bars=True, bar_color=None):
    """A flat panel of boards, with two bars on the front."""
    width = (high - low) / count
    for i in range(count):
        x = low + width * (i + 0.5)
        drop = part.rng.uniform(0, 0.02)
        part.box(x, y, z + drop * 0.3, width - 0.012, thick, h - drop, color, bevel=0.0, bottom=True)
    if bars:
        for level in (0.2, 0.78):
            part.box((low + high) / 2, y - thick / 2 - 0.018, z + h * level, (high - low) * 0.92, 0.04, 0.09, bar_color or color, bevel=0.0, bottom=True)


def frame(part, o, thick, color, wide=0.13, out=0.06, inner=0.035):
    """Two posts and a lintel around a hole. They stand out of the wall by `out` in front and by `inner` in the room.

    A post that ends in the plane of the wall flickers. The lintel stands out a little more than the posts, so it
    looks like one beam that lies on them.
    """
    if o.arch:
        return
    for x in (o.low - wide / 2 + 0.03, o.high + wide / 2 - 0.03):
        part.box(x, (thick + inner - out) / 2, o.z, wide, thick + out + inner, o.h - 0.02, color, bevel=0.0)
    front, back = -out * 1.6, thick + inner + 0.015
    part.box(o.u, (front + back) / 2, o.z + o.h - 0.03, o.w + wide * 2.1, back - front, wide * 1.2, color, bevel=0.025, bottom=True)


def voussoirs(part, o, color, count=9, size=0.24, out=0.035):
    """The ring of stones over an arch."""
    radius = o.w / 2
    rise = min(radius, o.h * 0.5)
    middle = o.z + o.h - rise
    for i in range(count):
        a, b = math.pi * i / count + 0.012, math.pi * (i + 1) / count - 0.012
        tall = size * (1.3 if i == count // 2 else 1.0)
        shade = part.pick(color)

        def at(angle, more, y):
            return (o.u - math.cos(angle) * (radius + more), y, middle + math.sin(angle) * (rise + more))

        inner, outer = -0.015, tall
        front = [at(a, inner, -out), at(b, inner, -out), at(b, outer, -out), at(a, outer, -out)]
        back = [at(a, inner, 0.05), at(b, inner, 0.05), at(b, outer, 0.05), at(a, outer, 0.05)]
        with part.solid():
            part.face(front, shade)
            for j in range(4):
                k = (j + 1) % 4
                part.face([front[k], front[j], back[j], back[k]], shade)


def door(part, o, thick, color=None, trim=None, open=88, leaves=1, step=True, stone=False):
    """A door that is open, so the light of the room shows. Its hinge is on the left."""
    color, trim = color or c.WOOD, trim or c.DARK_WOOD
    if o.arch:
        voussoirs(part, o, trim)
    else:
        frame(part, o, thick, trim, wide=0.16, out=0.08)
    height = o.h - (min(o.w / 2, o.h / 2) if o.arch else 0) - 0.04
    wide = o.w / leaves - 0.03
    for leaf in range(leaves):
        x, turn = (o.low + 0.02, open) if leaf == 0 else (o.high - 0.02, -open)
        with part.placed(x, thick * 0.6, o.z + 0.015, turn=turn):
            low, high = (0, wide) if leaf == 0 else (-wide, 0)
            planks(part, low, high, 0, height, 0, 0.05, color, count=4 if leaves == 1 else 3, bar_color=c.BRONZE if trim is c.MARBLE else trim)
            handle = high - 0.12 if leaf == 0 else low + 0.12
            part.box(handle, -0.05, height * 0.48, 0.06, 0.06, 0.12, c.BRONZE, bevel=0.0, bottom=True)
    if step:
        part.box(o.u, -0.22, 0, o.w + 0.5, 0.5, max(0.1, o.z), c.STONE, bevel=0.04)


def window(part, o, thick, shutter=c.TEAL, trim=None, open=14, bars=True, sill=True):
    """A window with a sill, open shutters and a wooden cross."""
    trim = trim or c.DARK_WOOD
    if o.arch:
        voussoirs(part, o, trim, count=7, size=0.18)
    else:
        part.box(o.u, 0.02, o.z + o.h - 0.02, o.w + 0.34, 0.16, 0.14, trim, bevel=0.02, bottom=True)
    if sill:
        part.box(o.u, -0.02, o.z - 0.09, o.w + 0.26, 0.24, 0.1, c.STONE, bevel=0.02)
    if bars:
        y = thick * 0.45
        part.box(o.u, y, o.z, 0.055, 0.05, o.h, trim, bevel=0.0)
        part.box(o.u, y, o.z + o.h * 0.5, o.w, 0.045, 0.05, trim, bevel=0.0, bottom=True)
    if shutter:
        wide, height = o.w / 2, o.h - (o.w * 0.3 if o.arch else 0.05)
        for side in (-1, 1):
            edge = o.low if side < 0 else o.high
            swing = open + part.rng.uniform(-6, 10)
            with part.placed(edge, -0.035, o.z + 0.02, turn=-side * swing):
                low, high = (-wide, 0) if side < 0 else (0, wide)
                planks(part, low, high, 0, height, 0, 0.045, shutter, count=1, bars=True)


def slit(part, o, thick):
    """A narrow hole for air, with a stone frame."""
    part.box(o.u, 0.0, o.z + o.h, o.w + 0.24, 0.12, 0.12, c.STONE, bevel=0.0, bottom=True)
    part.box(o.u, 0.0, o.z - 0.1, o.w + 0.24, 0.14, 0.1, c.STONE, bevel=0.0, bottom=True)
    part.box(o.u, thick * 0.5, o.z, 0.05, 0.05, o.h, c.IRON, bevel=0.0)
