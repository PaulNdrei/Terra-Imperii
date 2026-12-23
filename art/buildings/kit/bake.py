"""Paints soft light and shadow into the vertex colors, so the model needs no texture."""

import math

from mathutils import Vector, noise
from mathutils.bvhtree import BVHTree

REACH = 1.7  # metres: a surface nearer than this makes a shadow
RAYS = 28
SHADOW = (0.50, 0.38, 0.39)  # a warm shadow looks painted, a black one looks dirty
DUST = (0.72, 0.57, 0.39)


def _dome():
    """Directions over a half ball, more of them near its top."""
    result = []
    for i in range(RAYS):
        t = (i + 0.5) / RAYS
        r, a = math.sqrt(t), i * 2.399963
        result.append(Vector((r * math.cos(a), r * math.sin(a), math.sqrt(1 - t))))
    return result


DOME = _dome()


def tree_of(parts, loop=0.0):
    """loop adds a copy before and after each part, as the pieces of a road have neighbors."""
    points, faces = [], []
    for part in parts:
        for face in part.faces:
            for shift in (0, -loop, loop) if loop else (0,):
                faces.append(range(len(points), len(points) + len(face.points)))
                points += [p + Vector((0, shift, 0)) for p in face.points]
    return BVHTree.FromPolygons(points, [tuple(f) for f in faces]) if faces else None


def _reach(tree, start, way, limit):
    """The free distance. A face seen from its back means that the point is inside a piece: go on."""
    gone = 0.0
    for _ in range(4):
        place, normal, _index, distance = tree.ray_cast(start, way, limit - gone)
        if place is None:
            return limit
        gone += distance
        if normal.dot(way) < 0:
            return gone
        start, gone = place + way * 0.002, gone + 0.002
        if gone >= limit:
            return limit
    return limit


def openness(tree, point, normal, ground=0.0):
    """1 in the open air, 0 in a closed corner."""
    turn = Vector((0, 0, 1)).rotation_difference(normal).to_matrix()
    start = point + normal * 0.03
    dark = 0.0
    for ray in DOME:
        way = turn @ ray
        distance = REACH
        if way.z < -1e-4:
            distance = min(distance, max(0.0, (ground - start.z) / way.z))
        if tree:
            distance = _reach(tree, start, way, distance)
        dark += 1 - distance / REACH
    return 1 - dark / RAYS


def _cloud(point, size, loop):
    """Noise for the color. With a loop, both ends of a piece of road get the same value."""
    here = noise.noise(point * size)
    if not loop:
        return here
    there = noise.noise((point + Vector((0, loop, 0))) * size)
    t = min(1.0, max(0.0, -point.y / loop))
    return here * (1 - t) + there * t


def paint(part, tree, inside_tree, dusty=False, ground=0.0, loop=0.0):
    """Mixes the color of each corner with noise, with the shadow and with dust near the ground."""
    known = {}
    for face in part.faces:
        # The game hides the roof, so the top of a wall or of a column must not keep its shadow.
        used = inside_tree if face.inside or (dusty and face.normals[0].z > 0.9) else tree
        middle = sum(face.points, Vector()) / len(face.points)
        colors = []
        for point, normal, color in zip(face.points, face.normals, face.colors):
            key = (*(round(v, 3) for v in point), *(round(v, 1) for v in normal), face.inside)
            light = known.get(key)
            if light is None:
                # A corner often touches another piece. A step to the middle of the face avoids that.
                near = point.lerp(middle, min(0.25, 0.06 / max(0.06, (middle - point).length)))
                light = known[key] = openness(used, near, normal, ground)
            light = min(1.0, max(0.0, (light - 0.12) / 0.80)) ** 0.9
            cloud = 1 + 0.07 * _cloud(point, 0.8, loop) + 0.035 * _cloud(point, 3.1, loop)
            sky = 1 + 0.03 * normal.z
            if dusty and not face.inside and point.z < 0.7 and normal.z < 0.5:
                k = 0.24 * (1 - point.z / 0.7)
                color = tuple(a * (1 - k) + b * k for a, b in zip(color, DUST))
            colors.append(tuple(min(1.0, a * cloud * sky * (s + (1 - s) * light)) for a, s in zip(color, SHADOW)))
        face.colors = colors


