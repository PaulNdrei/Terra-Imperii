"""How a person stands, waits, talks and sits. A `Stand` gives a clip of the library the way of one kind of person."""

from dataclasses import dataclass

import numpy as np

from kit.keys import wave
from kit.pose import ANKLE
from kit.turns import around, between, euler, times, turned

from .gait import FORWARD, LEFT, UP, highest, leaning, plant, turn_arm, turn_chest


@dataclass(frozen=True)
class Stand:
    """Degrees and metres. The weight is on the left leg when `weight` is above 0."""

    foot: float  # from the middle line to each foot
    toes: float = 10
    weight: float = 0.0  # the hips go over one leg
    drop: float = 0  # the hip of the free leg goes down
    free: float = 0.0  # the free foot is before the other one
    knees: float = 0.992
    tall: float = 8  # the back is straighter than in the library
    lean: float = 0  # the chest leans against the hips
    chin: float = 4
    aside: float = 0  # the head leans to a side
    near: float = 8  # the arms hang nearer to the body
    hang: float = 3
    out: float = 0  # the lower arms point away from the body
    looks: float = 7  # how far the head looks around
    rock: float = 0.0  # the weight goes from leg to leg


STANDS = {
    "Man": Stand(foot=0.120, toes=16, weight=0.010, drop=-1, tall=11, near=5, hang=2),
    "Woman": Stand(foot=0.066, toes=8, weight=0.044, drop=8, free=0.075, tall=14, lean=5, chin=2, aside=4, near=10, hang=8, out=12),
    "Child": Stand(foot=0.075, toes=2, drop=2, tall=15, chin=-6, near=4, looks=20, rock=0.030),
    "Old": Stand(foot=0.095, toes=14, knees=0.965, tall=-4, chin=8, near=6, hang=-10, looks=5),
}


def stand(who, arms=True):
    """The change of a pose of the library to a stand. `arms` is False when they already have their place."""
    s = STANDS[who]

    def change(pose, share):
        side_way = s.weight + s.rock * wave(share, 1)
        drop = s.drop * (np.sign(s.weight) if s.weight else wave(share, 1))
        lean = leaning(pose)
        breath = float(pose.hips[2])
        feet = {}
        for side, sign in (("L", 1), ("R", -1)):
            out = around(UP, s.toes * sign)
            free = s.free if sign * s.weight < 0 else 0
            ankle = np.array((s.foot * sign, 0.045 - free, ANKLE[2]))
            feet[side] = (ankle, turned(around(UP, s.toes * 0.8 * sign), FORWARD), out, out)
        pose.hips = np.array((side_way, 0.030, 0.0))
        pose["Hips"] = euler(0, 0, -drop)
        pose.hips[2] = highest(pose, feet, s.knees) + min(0, breath - 0.84) * 0.3
        turn_chest(pose, euler(lean - s.tall, 0, s.lean * (np.sign(s.weight) or 1) * (1 if s.weight else wave(share, 1))))
        look = s.looks * wave(share, 1) + s.looks * 0.55 * wave(share, 1, 2, 0.2)
        pose["Head"] = times(euler(s.chin, look), euler(0, 0, -s.aside))
        pose["Neck"] = between(pose["Chest"], pose["Head"], 0.5)
        for side, sign in (("L", 1), ("R", -1)):
            plant(pose, side, *feet[side])
            if arms:
                turn_arm(pose, side, (0, 1, 0), s.near * sign)
                turn_arm(pose, side, LEFT, s.hang)
                turn_arm(pose, side, (0, 1, 0), -s.out * sign, "LowerArm")

    return change


def _on_chest(pose, v):
    return turned(pose["Chest"], v)


def _clasped(pose):
    """The hands rest in each other before the belly."""
    for side, sign, y in (("L", 1, -0.165), ("R", -1, -0.195)):
        pose.touch(side, pose.on("Spine", (0.018 * sign, y, 0.985 + 0.01 * sign)), _on_chest(pose, (-0.85 * sign, -0.35, -0.25)), _on_chest(pose, (-0.1 * sign, 1, 0.1)), elbow=_on_chest(pose, (0.9 * sign, 0.5, -0.8)), curl=26)


def _behind(pose):
    """The hands hold each other behind the back."""
    for side, sign, y in (("L", 1, 0.150), ("R", -1, 0.178)):
        pose.touch(side, pose.on("Hips", (0.030 * sign, y, 0.90 + 0.012 * sign)), _on_chest(pose, (-0.85 * sign, 0.15, -0.55)), _on_chest(pose, (0.0, 0.5 if side == "L" else 1, 0.1)), elbow=_on_chest(pose, (0.9 * sign, 0.9, -0.4)), curl=30)


def fold(who):
    """The second way to wait: a man folds the arms, a woman lays the hands together, and a child and an old person have them behind."""
    base = stand(who, arms=False)

    def change(pose, share):
        base(pose, share)
        if who == "Woman":
            _clasped(pose)
        elif who != "Man":
            _behind(pose)

    return change


def talk(who):
    """The hands of the library speak, and each kind of person stands in the own way."""
    s, base = STANDS[who], stand(who, arms=False)

    def change(pose, share):
        head = pose["Head"].copy()
        base(pose, share)
        pose["Head"] = between(pose["Head"], times(head, euler(0, 0, -s.aside * 1.5)), 0.6)
        pose["Neck"] = between(pose["Chest"], pose["Head"], 0.5)
        for side, sign in (("L", 1), ("R", -1)):
            turn_arm(pose, side, (0, 1, 0), s.near * 0.6 * sign)
            turn_arm(pose, side, LEFT, {"Woman": -14, "Child": -20, "Man": 0, "Old": 4}[who], "LowerArm")

    return change


# From the middle line to a knee and to a foot, the bend of the back, and the place of the hands on the legs.
SEATS = {"Man": (0.135, 0.150, 9, 0.62), "Woman": (0.055, 0.050, -2, 0.42), "Child": (0.09, 0.08, 0, 0.30), "Old": (0.105, 0.105, 16, 0.66)}


def sit(who):
    """A man sits wide with the hands on the knees, and a woman upright with the hands in the lap."""
    knee, foot, bend, reach = SEATS[who]

    def change(pose, share):
        breath = 1.2 * wave(share, 1)
        turn_chest(pose, euler(bend + breath, 0, 0))
        pose["Head"] = euler(4, 8 * wave(share, 1))
        pose["Neck"] = between(pose["Chest"], pose["Head"], 0.5)
        for side, sign in (("L", 1), ("R", -1)):
            ankle = pose.place("Foot" + side) * (0, 1, 1) + (foot * sign, 0, 0)
            if who == "Child":
                ankle += (0, -0.06 * wave(share, 1, 2, 0 if side == "L" else 0.5) - 0.05, 0.05)
            hip = pose.place("Thigh" + side)
            way = np.array((knee * sign, -0.42, hip[2] + 0.05)) - (hip + ankle) / 2
            flat = around(UP, 8 * sign if who in ("Man", "Old") else 0)
            plant(pose, side, ankle, way, flat, flat)
        for side, sign in (("L", 1), ("R", -1)):
            hip, end = pose.place("Thigh" + side), pose.place("Shin" + side)
            spot = hip + (end - hip) * reach + (0, 0, 0.085)
            if who == "Woman":
                spot = spot * (0, 1, 1) + (0.022 * sign, 0, 0.012 * (sign < 0))
            inward = -0.95 if who == "Woman" else -0.25
            pose.touch(side, spot, (inward * sign, -0.7, -0.25), (0, 0, -1), elbow=(0.9 * sign, 0.6, -0.5), curl=22)

    return change
