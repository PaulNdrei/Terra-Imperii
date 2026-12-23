"""Tiled, thatched and boarded roofs. The tiles are real shapes in rows, each with its own color."""

import math

from mathutils import Vector

from . import palette as c

SLAB = 0.09  # thickness of the boards under the tiles


def _clip(points, normals, edges):
    """Cuts a polygon with half planes (a, b, d) of the slope: it keeps a*u + b*v + d >= 0."""
    for a, b, d in edges:
        out_p, out_n = [], []
        for i in range(len(points)):
            p, q, np, nq = points[i - 1], points[i], normals[i - 1], normals[i]
            dp, dq = a * p.x + b * p.y + d, a * q.x + b * q.y + d
            if (dp >= 0) != (dq >= 0):
                t = dp / (dp - dq)
                out_p.append(p.lerp(q, t))
                out_n.append(np.lerp(nq, t))
            if dq >= 0:
                out_p.append(q)
                out_n.append(nq)
        points, normals = out_p, out_n
        if len(points) < 3:
            return [], []
    return points, normals


def tiled_slope(part, left, right, up, col=0.46, row=0.62, edges=(), colors=None, join=1):
    """Tiles from the eave (left to right, seen from outside) along the vector `up` to the ridge.

    join draws that many flat tiles as one, to save triangles. With 3 or more, the round tiles are simpler too.
    """
    left, right, up = Vector(left), Vector(right), Vector(up)
    u_way, v_way = (right - left).normalized(), up.normalized()
    out = u_way.cross(v_way)
    width, length = (right - left).length, up.length
    cols, rows = max(2, round(width / col)), max(2, round(length / row))
    col, row = width / cols, length / rows
    rng, colors = part.rng, colors or c.TILES

    def put(points, shade, normals=None):
        flat = (points[1] - points[0]).cross(points[2] - points[0]).normalized()
        points, normals = _clip(points, normals or [flat] * len(points), edges)
        if points:
            turn = [u_way * n.x + v_way * n.y + out * n.z for n in normals]
            part.face([left + u_way * p.x + v_way * p.y + out * p.z for p in points], shade, turn)

    arc = [(-1.0, 0.0), (-0.55, 0.85), (0.55, 0.85), (1.0, 0.0)]
    lean = [Vector((-0.9, 0, 0.45)), Vector((-0.45, 0, 0.9)), Vector((0.45, 0, 0.9)), Vector((0.9, 0, 0.45))]
    if join > 2:
        arc, lean = [(-1.0, 0.0), (0.0, 1.0), (1.0, 0.0)], [lean[0], Vector((0, 0, 1)), lean[3]]
    for r in range(rows):
        v0, v1 = r * row, min(length, (r + 1.12) * row)
        band = 1 + 0.05 * math.sin(r * 2.3) - 0.03 * (r % 2)
        for i in range(cols + 1):
            shade = tuple(min(1, k * band) for k in part.pick(colors, 0.06))
            lift, slip = rng.uniform(0, 0.012), rng.uniform(-0.035, 0.02) if r else rng.uniform(-0.02, 0.02)
            if i < cols and i % join == 0:
                a, b, low = i * col, min(cols, i + join) * col, v0 + slip
                dark = tuple(k * 0.86 for k in shade)
                with part.solid():
                    put([Vector((a, low, 0.055)), Vector((b, low, 0.055)), Vector((b, v1, 0.012)), Vector((a, v1, 0.012))], dark)
                    put([Vector((a, low, -0.01)), Vector((b, low, -0.01)), Vector((b, low, 0.055)), Vector((a, low, 0.055))], dark)
            size, high = col * 0.27, col * 0.27 + 0.05
            x, low = i * col + rng.uniform(-0.012, 0.012), v0 + slip - 0.03
            front = [Vector((x + s * size, low, 0.03 + t * high + lift)) for s, t in arc]
            back = [Vector((x + s * size * 0.84, v1, t * high * 0.78)) for s, t in arc]
            with part.solid():
                for j in range(len(arc) - 1):
                    put([front[j], front[j + 1], back[j + 1], back[j]], shade, [lean[j], lean[j + 1], lean[j + 1], lean[j]])
                put(front[::-1], tuple(k * 0.72 for k in shade))


def ridge(part, a, b, size=0.2, step=0.5, colors=None):
    """Round cover tiles on a ridge or on a hip, from the low end to the high end."""
    drop = Vector((0, 0, 0.05))
    a, b = Vector(a) - drop, Vector(b) - drop
    way = (b - a).normalized()
    side = way.cross(Vector((0, 0, 1))).normalized()
    top = side.cross(way)
    # Mortar fills the hole between the two slopes.
    part.beam(a + way * 0.06 - top * 0.05, b - way * 0.06 - top * 0.05, size * 1.5, 0.13, c.DARK_RED, up=top)
    count = max(2, round((b - a).length / step))
    piece = (b - a) / count
    for i in range(count):
        start, stop = a + piece * i - way * 0.03, a + piece * (i + 1.08)
        rings = []
        for end, k in ((start, 1.08), (stop, 0.88)):
            angles = [math.pi * (1 - j / 4) for j in range(5)]
            rings.append([end + side * math.cos(t) * size * k + top * (math.sin(t) * size * k * 0.95 - 0.03) for t in angles])
        shade = part.pick(colors or c.RIDGE)
        part.loft(rings, lambda *_: shade, top=False, closed=False)
        part.face(rings[0][::-1], tuple(k * 0.7 for k in shade))
        if i == count - 1:
            part.face(rings[1], tuple(k * 0.8 for k in shade))


def _deck(part, points, color=None):
    """The boards under the tiles, seen from the room and under the eaves."""
    part.face([Vector(p) for p in points][::-1], part.pick(color or c.WOOD))


def _rafters(part, left, right, up, step=0.95, tail=None):
    """Beams under the slope. Their ends show under the eave."""
    left, right, up = Vector(left), Vector(right), Vector(up)
    out = (right - left).cross(up).normalized()
    count = max(2, round((right - left).length / step))
    for i in range(count + 1):
        t = (i + 0.12) / (count + 0.24)
        foot = left.lerp(right, t) - out * 0.075 + up.normalized() * 0.05
        part.beam(foot, foot + (up if tail is None else up.normalized() * tail), 0.1, 0.13, c.DARK_WOOD, up=out)


def _barge(part, low, high, color, size=0.24):
    """The board on the edge of a gable. It covers the ends of the tiles."""
    low, high = Vector(low), Vector(high)
    part.beam(low, high, 0.07, size, color, up=(0, 0, 1))


def gable_roof(part, x0, y0, x1, y1, z, rise, eave=0.45, side=0.4, col=0.46, row=0.62, wall=c.CREAM, trim=None, colors=None, thick=0.3, vent=True, join=1):
    """A roof with its ridge along x, over the outer lines of the walls. The end walls belong to it."""
    half, middle = (y1 - y0) / 2, (y0 + y1) / 2
    pitch = rise / half
    top = z + rise
    a, b = x0 - side, x1 + side
    slope = Vector((0, half + eave, rise + eave * pitch))
    for sign in (-1, 1):
        left, right = Vector((a, middle + sign * (half + eave), z - eave * pitch)), Vector((b, middle + sign * (half + eave), z - eave * pitch))
        up, lift = Vector((0, -sign * slope.y, slope.z)), Vector((0, sign * slope.z, slope.y)).normalized() * SLAB
        if sign > 0:
            left, right = right, left
        _deck(part, [left, right, right + up, left + up])
        tiled_slope(part, left + lift, right + lift, up, col, row, colors=colors, join=join)
        part.beam(left + lift * 0.45, right + lift * 0.45, 0.06, 0.15, trim or c.DARK_WOOD, up=lift)
        _rafters(part, left, right, up)
        for x in (a + 0.02, b - 0.02):
            foot = Vector((x, left.y, left.z)) + lift * 0.7
            _barge(part, foot - up.normalized() * 0.05, foot + up * 1.03 + Vector((sign * 0.003, 0, 0)), trim or c.DARK_WOOD)
    ridge(part, (a - 0.04, middle, top + SLAB + 0.03), (b + 0.04, middle, top + SLAB + 0.03))
    if wall:
        for x, face, back in ((x0, -1, x0 + thick), (x1, 1, x1 - thick)):
            _gable(part, x, face, y0, y1, z, rise, wall)
            _gable(part, back, -face, y0, y1, z, rise, wall)
            part.beam((x + face * 0.03, y0 + 0.05, z + 0.04), (x + face * 0.03, y1 - 0.05, z + 0.04), 0.1, 0.16, trim or c.DARK_WOOD)
            if vent:
                with part.placed(x, middle, z + rise * 0.36, turn=90 * face):
                    part.box(0, 0, 0, 0.42, 0.1, 0.42, trim or c.DARK_WOOD, bevel=0.0, bottom=True)
                    part.box(0, -0.03, 0.06, 0.28, 0.08, 0.3, c.SOOT, bevel=0.0)


def _gable(part, x, face, y0, y1, z, rise, color):
    """The triangle of wall under a ridge, in strips so that it takes a soft shadow."""
    steps = 6
    middle, half = (y0 + y1) / 2, (y1 - y0) / 2
    for i in range(steps):
        a, b = y0 + (y1 - y0) * i / steps, y0 + (y1 - y0) * (i + 1) / steps
        ha, hb = (rise * (1 - abs(y - middle) / half) for y in (a, b))
        points = [(x, a, z), (x, b, z), (x, b, z + hb), (x, a, z + ha)]
        if ha < 1e-3:
            points = points[:3]
        elif hb < 1e-3:
            points = [points[0], points[1], points[3]]
        part.face(points if face > 0 else points[::-1], part.pick(color, 0.02))


def hip_roof(part, x0, y0, x1, y1, z, rise, eave=0.45, col=0.46, row=0.62, colors=None, trim=None):
    """Four slopes. The ridge follows the longer side."""
    if (y1 - y0) > (x1 - x0):
        with part.placed((x0 + x1) / 2, (y0 + y1) / 2, 0, turn=90):
            w, d = (y1 - y0) / 2, (x1 - x0) / 2
            return hip_roof(part, -w, -d, w, d, z, rise, eave, col, row, colors, trim)
    half = (y1 - y0) / 2
    pitch = rise / half
    low, run = z - eave * pitch, half + eave
    a, b, front, back, middle = x0 - eave, x1 + eave, y0 - eave, y1 + eave, (y0 + y1) / 2
    corners = [(a, front, low), (b, front, low), (b, back, low), (a, back, low)]
    tops = [(a + run, middle, z + rise), (b - run, middle, z + rise)]
    for i, (p, q) in enumerate(zip(corners, corners[1:] + corners[:1])):
        slope(part, p, q, run, pitch * run, col, row, hips=True, colors=colors, trim=trim)
        top = tops[0] if i in (0, 3) else tops[1]
        lift = Vector((0, 0, SLAB + 0.05))
        ridge(part, Vector(p) + lift, Vector(top) + lift, size=0.17)
    if tops[1][0] - tops[0][0] > 0.2:
        lift = Vector((0, 0, SLAB + 0.06))
        ridge(part, Vector(tops[0]) + lift, Vector(tops[1]) + lift)
    return None


def slope(part, left, right, run, rise, col=0.46, row=0.62, hips=False, valleys=False, colors=None, trim=None, join=1, tails=0.95):
    """One slope over an eave line. Hips make it narrow at the top, valleys make it wide."""
    left, right = Vector(left), Vector(right)
    along = (right - left).normalized()
    inward = Vector((-along.y, along.x, 0))
    up = inward * run + Vector((0, 0, rise))
    out = along.cross(up).normalized()
    width, length = (right - left).length, up.length
    k = run / length  # one metre up the slope moves the hip k metres along the eave
    first, last, edges, grow = left, right, [], 0.0
    if hips:
        edges, grow = [(1, -k, 0.0), (-1, -k, width)], -run
    elif valleys:
        edges, grow = [(1, k, -run), (-1, k, width + run)], run
        first, last = left - along * run, right + along * run
    deck = [left, right, right + along * grow + up, left - along * grow + up]
    _deck(part, deck if width + grow * 2 > 0.05 else deck[:3])
    lift = out * SLAB
    tiled_slope(part, first + lift, last + lift, up, col, row, edges=edges, colors=colors, join=join)
    part.beam(left + lift * 0.45, right + lift * 0.45, 0.06, 0.15, trim or c.DARK_WOOD, up=lift)
    if tails:
        _rafters(part, left + along * 0.35, right - along * 0.35, up, step=tails, tail=0.9)


def shed_roof(part, x0, y0, x1, y1, z, rise, eave=0.4, side=0.25, col=0.46, row=0.62, colors=None, trim=None):
    """One slope that falls to the front (-y). z is the height over the front line y0."""
    pitch = rise / (y1 - y0)
    left, right = Vector((x0 - side, y0 - eave, z - eave * pitch)), Vector((x1 + side, y0 - eave, z - eave * pitch))
    up = Vector((0, y1 - y0 + eave, rise + eave * pitch))
    out = (right - left).cross(up).normalized() * SLAB
    _deck(part, [left, right, right + up, left + up])
    tiled_slope(part, left + out, right + out, up, col, row, colors=colors)
    part.beam(left + out * 0.45, right + out * 0.45, 0.06, 0.15, trim or c.DARK_WOOD, up=out)
    _rafters(part, left, right, up)
    for x in (left.x + 0.02, right.x - 0.02):
        foot = Vector((x, left.y, left.z)) + out * 0.7
        _barge(part, foot, foot + up, trim or c.DARK_WOOD)


def round_roof(part, x, y, z, radius, rise, sides=8, eave=0.5, col=0.46, row=0.62, turn=0.0, finial=True):
    """A pointed roof over a building with many equal sides."""
    pitch = rise / (radius * math.cos(math.pi / sides))
    wide = radius + eave
    low = z - eave * math.cos(math.pi / sides) * pitch
    angles = [math.radians(turn) + math.tau * i / sides for i in range(sides)]
    corners = [Vector((x + math.cos(t) * wide, y + math.sin(t) * wide, low)) for t in angles]
    top = Vector((x, y, z + rise))
    for i, p in enumerate(corners):
        q = corners[(i + 1) % sides]
        along = (q - p).normalized()
        up = top - (p + q) / 2
        width, length = (q - p).length, up.length
        k = width / 2 / length
        out = along.cross(up).normalized()
        _deck(part, [p, q, top])
        tiled_slope(part, p + out * SLAB, q + out * SLAB, up, col, row, edges=[(1, -k, 0), (-1, -k, width)])
        part.beam(p + out * SLAB * 0.45, q + out * SLAB * 0.45, 0.06, 0.15, c.DARK_WOOD, up=out)
        ridge(part, p + Vector((0, 0, SLAB + 0.05)), top + Vector((0, 0, SLAB + 0.02)), size=0.13)
        part.beam(p - out * 0.1, top - Vector((0, 0, 0.2)), 0.12, 0.15, c.DARK_WOOD, ends=False)
    if finial:
        part.lathe(x, y, top.z + 0.05, [(0.26, 0), (0.28, 0.12), (0.12, 0.2), (0.17, 0.36), (0.13, 0.5), (0.02, 0.66)], c.RIDGE[0], sides=8)


def thatch_roof(part, x0, y0, x1, y1, z, rise, eave=0.6, layers=5, points=40, ridge_part=0.45, colors=None):
    """Thick layers of straw with ragged edges, and crossed poles on the ridge."""
    cx, cy, hx, hy = (x0 + x1) / 2, (y0 + y1) / 2, (x1 - x0) / 2, (y1 - y0) / 2
    rng, colors = part.rng, colors or c.THATCH
    pitch = rise / hy
    low = z - eave * pitch
    length = hx * ridge_part

    def ring(t, out=0.0, ragged=0.0, drop=0.0):
        half_x = (hx + eave) * (1 - t) + length * t + out
        half_y = (hy + eave) * (1 - t) + 0.06 * t + out
        result = []
        for i in range(points):
            angle = math.tau * (i + 0.5) / points
            ca, sa = math.cos(angle), math.sin(angle)
            power = 0.42
            px = math.copysign(abs(ca) ** power, ca) * half_x
            py = math.copysign(abs(sa) ** power, sa) * half_y
            fall = rng.uniform(-ragged, ragged)
            result.append((cx + px * (1 + fall * 0.12), cy + py * (1 + fall * 0.12), low + (z + rise - low) * t - drop + fall))
        return result

    part.loft([ring(0.62), ring(0.0, -0.1)][::-1], lambda *_: c.DARK_WOOD[0], smooth=False, top=False)
    part.faces[-points:] = [_flip(face) for face in part.faces[-points:]]
    for i in range(layers):
        a, b = i / layers, min(1.0, (i + 1.25) / layers)
        shades = [part.pick(colors, 0.045) for _ in range(points)]
        rings = [ring(a, -0.1, 0.0, 0.02), ring(a, 0.06, 0.085, 0.06), ring(a + 0.05, 0.1, 0.02, -0.07), ring(b, 0.03, 0.0, -0.05)]
        tone = (0.62, 0.9, 1.0)
        part.loft(rings, lambda r, s, tone=tone, shades=shades: tuple(k * tone[min(r, 2)] for k in shades[s]), top=i == layers - 1, crease={1, 2})
    top = z + rise + 0.04
    part.rod((cx - length - 0.2, cy, top), (cx + length + 0.2, cy, top), 0.15, colors, sides=8)
    count = max(3, round(length * 2 / 0.6) + 1)
    for i in range(count):
        x = cx - length + 0.05 + (length * 2 - 0.1) * i / (count - 1)
        for sign in (-1, 1):
            part.rod((x + sign * 0.03, cy - sign * 0.5, top - 0.5 * pitch + 0.02), (x + sign * 0.03, cy + sign * 0.24, top + 0.24 * pitch + 0.16), 0.045, c.DARK_WOOD, sides=5)


def _flip(face):
    face.points, face.normals = face.points[::-1], [-n for n in face.normals[::-1]]
    face.colors = face.colors[::-1]
    return face


def board_roof(part, x0, y0, x1, y1, z, rise, eave=0.4, side=0.3, board=0.32, color=None):
    """A simple roof of boards that falls to the front, held by battens and stones."""
    pitch = rise / (y1 - y0)
    count = round((x1 - x0 + side * 2) / board)
    rng = part.rng
    for i in range(count):
        x = x0 - side + board * (i + 0.5)
        lift = 0.0 if i % 2 else 0.035
        more = rng.uniform(-0.08, 0.1)
        part.beam((x, y0 - eave - more, z - (eave + more) * pitch + 0.1 + lift), (x, y1 + 0.2, z + rise + 0.2 * pitch + 0.1 + lift), board + 0.03, 0.045, color or c.WOOD)
    for t in (0.12, 0.5, 0.88):
        y = y0 + (y1 - y0) * t
        part.beam((x0 - side + 0.03, y, z + rise * t + 0.18), (x1 + side - 0.03, y, z + rise * t + 0.18), 0.09, 0.07, c.DARK_WOOD)
    for i in range(max(2, round((x1 - x0) / 1.5)) + 1):
        x = x0 + (x1 - x0) * i / max(2, round((x1 - x0) / 1.5))
        part.beam((x, y0 - eave * 0.7, z - eave * 0.7 * pitch), (x, y1, z + rise), 0.12, 0.15, c.DARK_WOOD)
