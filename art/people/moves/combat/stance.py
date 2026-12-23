"""The ready stance, and how a movement leaves it and comes back.

A `State` names everything that a fighter can move. Each movement gives keys only for the parts that it changes, and
all the others stay as in the stance. So every movement begins and ends in the same pose.
"""

import numpy as np

from kit.clip import make
from kit.keys import Track
from kit.pose import BALL, Pose
from kit.turns import back, times, turned, unit

SWORD, SPEAR, BOW = "", "Spear", "Bow"  # what the game writes after the name of a movement
GRIP = 45.0  # degrees that a shield turns in the hand of a fighter, because a wrist cannot bend so far
ARMED = (SWORD, SPEAR)
ALL = (SWORD, SPEAR, BOW)

# Places are in metres from the middle of the feet, and turns are in degrees. A foot is (x, y, yaw, lift, heel).
_BODY = {
    "x": 0.0, "y": 0.0, "drop": 0.085, "yaw": -18.0, "pitch": 3.0, "bend": 9.0, "twist": -6.0, "side": 0.0, "look": 3.0, "face": 0.0,
    "left_foot": (0.12, -0.20, 6, 0, 0), "right_foot": (-0.15, 0.24, -42, 0, 14), "knee": (0, -1, 0.0),
    # The hand with the shield. `front` is where the shield looks, and `top` is where its upper border is.
    "guard": (0.13, -0.39, 0.98), "front": (0.16, -1, 0.04), "top": (0, 0.06, 1),
    # The hand with the weapon, the way to the point, and the way of the edge.
    "hand": (-0.29, -0.22, 1.02), "axis": (0.12, -0.80, 0.55), "edge": (0, -0.55, -0.80), "elbow": (-0.7, 0.6, -0.7), "left_elbow": (0.8, 0.5, -0.6),
    "loose": 0.0,  # 1: the hands move with the chest. 0: they stay at their place in the world.
}  # fmt: skip
READY = {
    SWORD: _BODY,
    SPEAR: _BODY | {"hand": (-0.31, -0.14, 1.01), "axis": (0.10, -0.97, 0.16), "elbow": (-0.6, 0.9, -0.3)},
    BOW: _BODY
    | {
        "yaw": -30.0, "twist": -10.0, "guard": (0.20, -0.38, 0.93), "front": (0.80, -0.35, 0.0), "top": (0.30, 0.55, 0.45),
        "hand": (-0.27, -0.14, 0.90), "axis": (0.35, -0.85, -0.35), "edge": (0.1, -0.35, -0.9),
    },
}  # fmt: skip


def _chest(state):
    pose = Pose()
    pose.body(**{name: state[name] for name in ("x", "y", "drop", "yaw", "pitch", "bend", "twist", "side", "look", "face")})
    return pose


def shape(state, weapon=SWORD):
    """The pose of a state."""
    pose = _chest(state)
    for side, name in (("L", "left_foot"), ("R", "right_foot")):
        x, y, yaw, lift, heel = state[name]
        knee = np.asarray(state["knee"], float) + turned((np.cos(np.radians(yaw) / 2), 0, 0, np.sin(np.radians(yaw) / 2)), (0, -1, 0))
        pose.foot(side, x, BALL[1] + y, yaw=yaw, heel=heel, z=lift, knee=knee)
    move, turn = _follow(pose, state["loose"], weapon)
    front, top = unit(turn(state["front"])), turn(state["top"])
    top = unit(top - front * np.dot(top, front))
    pose.grip = state["grip"]
    tilt = np.radians(pose.grip)
    reach = front * np.sin(tilt) - top * np.cos(tilt)
    pose.hold("L", move(state["guard"]), np.cross(front, top), reach=reach, elbow=turn(state["left_elbow"]))
    wield(pose, move(state["hand"]), turn(state["axis"]), turn(state["edge"]), turn(state["elbow"]))
    return pose


def _follow(pose, share, weapon):
    """How a point and a way of the stance move with the chest."""
    if share <= 0:
        return (lambda p: np.asarray(p, float)), (lambda v: np.asarray(v, float))
    old = _chest(READY[weapon])
    change = times(pose["Chest"], back(old["Chest"]))
    now, before = pose.place("Chest"), old.place("Chest")

    def move(p):
        p = np.asarray(p, float)
        return p * (1 - share) + (now + turned(change, p - before)) * share

    def turn(v):
        v = np.asarray(v, float)
        return v * (1 - share) + turned(change, v) * share

    return move, turn


def wield(pose, point, axis, edge, elbow, most=48):
    """Holds a weapon in the right hand. The wrist bends first, and then the handle turns in the hand, as in life."""
    axis = unit(axis)
    edge = unit(np.asarray(edge, float) - axis * np.dot(edge, axis))
    thumb, out = axis, edge
    for _ in range(3):
        pose.hold("R", point, thumb, reach=out, elbow=elbow)
        arm = unit(pose.place("HandR") - pose.place("LowerArmR"))
        lean = np.degrees(np.arctan2(np.dot(arm, axis), np.dot(arm, edge)))
        lean = np.radians(np.clip(lean, -10, most))
        thumb, out = axis * np.cos(lean) - edge * np.sin(lean), edge * np.cos(lean) + axis * np.sin(lean)
    pose.hold("R", point, thumb, reach=out, elbow=elbow)
    pose.tool_at(point, axis, edge)


def act(name, seconds, weapon, start=None, end=None, change=None, grip=(GRIP, GRIP), loop=False, stride=0.0, way=(0, -1), facts=None, **keys):
    """A movement from the stance. A key is (time, value), and "hit" at its end stops the part at once.

    `grip` goes evenly from the first number to the second one, and the game does the same with the shield.
    `start` and `end` are the parts that are different from the stance there. `change(state, t)` has the last word.
    """
    first, last = READY[weapon] | (start or {}), READY[weapon] | (end or {})
    if weapon == BOW:
        grip = (0.0, 0.0)
    tracks = {}
    for part in first:
        middle = keys.pop(part, [])
        if middle or first[part] is not last[part]:
            tracks[part] = Track([(0.0, first[part]), *middle, (seconds, last[part])])
    if keys:
        raise ValueError(f"{name} moves parts that nobody has: {sorted(keys)}")

    def pose_at(t):
        state = first | {part: track(t) for part, track in tracks.items()}
        state["grip"] = grip[0] + (grip[1] - grip[0]) * t / seconds
        if change:
            change(state, t)
        return shape(state, weapon)

    clip = make(name + weapon, seconds, pose_at, loop=loop, stride=stride)
    clip.way = way
    clip.facts = {"grip": grip} | (facts or {})
    return clip
