"""Numbers about a clip that a picture does not show: feet that slide, and things that go through each other."""

import numpy as np

from .turns import back, turned

LARGE_SHIELD = (0.52, 0.335)  # half the height and half the width, in metres
SHIELD_FRONT = 0.092  # from the hand to the front of the large shield, at its middle


def bulge(z):
    """The large shield is a part of a wide pipe: its long sides come back to the body."""
    return SHIELD_FRONT - 0.115 * (z / LARGE_SHIELD[1]) ** 2


def slide(clip):
    """How far the lowest foot moves over the ground in one step, in centimetres. A good clip has less than 2."""
    worst, steps = 0.0, len(clip.poses) - 1
    speed = np.array(clip.way) * clip.stride / steps
    run = {"L": 0.0, "R": 0.0}
    for a, b in zip(clip.poses, clip.poses[1:]):
        for side in "LR":
            p, q = a.place("Toes" + side), b.place("Toes" + side)
            on_ground = max(p[2], q[2]) < 0.022
            moved = np.array((q[0] - p[0], q[1] - p[1])) + speed
            run[side] = run[side] + moved if on_ground else np.zeros(2)
            worst = max(worst, float(np.linalg.norm(run[side])))
    return worst * 100


def stands(clip):
    """The share of the poses with a foot on the ground. When it is low, `slide` says nothing."""
    return sum(any(p.place("Toes" + side)[2] < 0.022 for side in "LR") for p in clip.poses) / len(clip.poses)


def weapon_line(pose, low, high, count=30):
    """Points along a weapon in the right hand."""
    place, turn = pose.tool_frame()
    way = turned(turn, (0, 0, 1))
    return [place + way * s for s in np.linspace(low, high, count) if abs(s) > 0.085]


def _limb(point, a, b):
    way = b - a
    share = min(max(float(np.dot(point - a, way) / np.dot(way, way)), 0), 1)
    return float(np.linalg.norm(point - a - way * share))


def room_to_body(pose, points):
    """The smallest distance in metres between some points and the skin of the head, the trunk and the legs."""
    head = pose.place("Head") + turned(pose["Head"], (0, -0.004, 0.125))
    trunk = []
    for side in (-0.07, 0.07):
        low, high = pose.on("Hips", (side, 0.01, 0.86)), pose.on("Chest", (side, 0.01, 1.27))
        trunk.append((low, pose.on("Spine", (side, 0.01, 1.03)), 0.105))
        trunk.append((pose.on("Spine", (side, 0.01, 1.03)), high, 0.105))
    legs = [(pose.place(a + s), pose.place(b + s), r) for s in "LR" for a, b, r in (("Thigh", "Shin", 0.065), ("Shin", "Foot", 0.045))]
    room = [float(np.linalg.norm(p - head)) - 0.135 for p in points]
    room += [_limb(p, a, b) - r for p in points for a, b, r in trunk + legs]
    return min(room)


def room_to_arm(pose, points):
    """The same to the skin of the right arm. The hand holds the weapon, so its points do not count."""
    hand = pose.place("HandR")
    upper, lower = pose.place("UpperArmR"), pose.place("LowerArmR")
    room = [_limb(p, upper, lower) - 0.045 for p in points]
    return min(room + [_limb(p, lower, hand) - 0.036 for p in points if np.linalg.norm(p - hand) > 0.16])


def crosses_shield(pose, points):
    """True when a line of points goes through the large shield."""
    place, turn = pose.left_frame()
    sides = []
    for p in points:
        x, y, z = turned(back(turn), p - place)
        inside = abs(y) < LARGE_SHIELD[0] and abs(z) < LARGE_SHIELD[1]
        sides.append(np.sign(x - bulge(z) + 0.011) if inside else 0)
    return any(a * b < 0 for a, b in zip(sides, sides[1:]))


def body_in_shield(pose):
    """How far in metres a knee, a shin, a foot or the head comes through the front of the large shield."""
    place, turn = pose.left_frame()
    parts = [(pose.place("Shin" + s), 0.05) for s in "LR"] + [(pose.place("Toes" + s), 0.03) for s in "LR"]
    parts += [((pose.place("Shin" + s) + pose.place("Foot" + s)) / 2, 0.045) for s in "LR"]
    parts.append((pose.place("Head") + turned(pose["Head"], (0, -0.004, 0.125)), 0.125))
    worst = -1.0
    for point, r in parts:
        x, y, z = turned(back(turn), point - place)
        if abs(y) < LARGE_SHIELD[0] and abs(z) < LARGE_SHIELD[1]:
            worst = max(worst, min(x + r - bulge(z) + 0.022, 0.5) if x < 0.4 else -1.0)
    return worst


def lowest(pose, points):
    """The height of the lowest point of a weapon, of the large shield and of the body."""
    place, turn = pose.left_frame()
    h, w = LARGE_SHIELD
    corners = [place + turned(turn, (bulge(z) - 0.022, y, z)) for y in (h, -h) for z in (w, 0, -w)]
    body = [pose.place(name) for name in ("Hips", "Chest", "Head", "ShinL", "ShinR", "LowerArmL", "LowerArmR", "HandL", "HandR")]
    return {"weapon": min(p[2] for p in points), "shield": min(p[2] for p in corners), "body": min(p[2] for p in body)}
