"""How a person walks. One walk of the library is the base, and a `Gait` gives it the way of one kind of person."""

from dataclasses import dataclass

import numpy as np

from kit.clip import library
from kit.pose import BALL, SHIN, THIGH
from kit.turns import NONE, around, back, between, euler, times, turned

FORWARD, UP, LEFT = np.array((0, -1.0, 0)), np.array((0, 0, 1.0)), np.array((1.0, 0, 0))
ARM = ("Shoulder", "UpperArm", "LowerArm", "Hand", "Fingers", "Tips", "Thumb")


@dataclass(frozen=True)
class Gait:
    """Degrees and metres. Each swing goes as far to one side as to the other."""

    step: float  # the length of the step, as a share of the one of the library
    foot: float  # from the middle line to each foot
    toes: float  # the toes point out
    sway: float  # the hips go over the foot that stands
    drop: float  # the hip of the free leg goes down
    turn: float  # the hips turn with the leg
    shoulders: float  # the shoulders turn against the hips
    rock: float  # the chest leans over the foot that stands
    bounce: float  # up and down, as a share of the library
    tall: float  # the back is straighter than in the library
    chin: float  # the head looks down
    swing: float  # the arms swing more than in the library
    hang: float  # the arms hang more to the back
    near: float  # the arms hang nearer to the body
    bend: float  # the elbows bend more
    out: float  # the lower arms point away from the body


MAN = Gait(step=1.10, foot=0.100, toes=11, sway=0.012, drop=1.5, turn=3, shoulders=12, rock=3.5, bounce=1.0, tall=9, chin=5, swing=8, hang=3, near=-3, bend=-16, out=0)
WOMAN = Gait(step=0.90, foot=0.064, toes=2, sway=0.040, drop=8.5, turn=10, shoulders=5, rock=-1.5, bounce=0.8, tall=13, chin=1, swing=-7, hang=11, near=7, bend=-12, out=14)
COUNT = 40  # moments of one turn, for the height of the hips
REACH = (THIGH + SHIN) * 0.996  # a leg that stands is nearly straight, and never quite


def walk(gait):
    """Gives the change of one pose of `Walk_Loop`. The left heel lands at 0, and the right one at 0.5."""
    raw, _ = library("Walk_Loop", 1.0)
    limit = np.array([_highest(raw(i / COUNT), i / COUNT, gait) for i in range(COUNT)])
    around_ = np.arange(-6, 7)
    soft = sum(np.roll(limit, k) * w for k, w in zip(around_, np.exp(-((around_ / 1.8) ** 2)))) / np.exp(-((around_ / 1.8) ** 2)).sum()
    soft = soft.mean() + (soft - soft.mean()) * gait.bounce
    heights = soft - max(0, (soft - limit).max())
    return lambda pose, share: _change(pose, share, gait, float(np.interp(share * COUNT, range(COUNT + 1), [*heights, heights[0]])))


def _hips(pose, share, gait, height):
    on_left = np.sin(2 * np.pi * share - 0.35)  # 1 when the body stands on the left leg
    left_front = np.cos(2 * np.pi * share)
    pose.hips = np.array((gait.sway * on_left, pose.hips[1], height))
    pose["Hips"] = euler(0, -gait.turn * left_front, -gait.drop * on_left)
    return on_left, left_front


def _highest(pose, share, gait):
    """The highest place of the hips where both feet still reach their places."""
    feet = _feet(pose, gait)
    _hips(pose, share, gait, 0)
    tops = []
    for side in "LR":
        hip, ankle = pose.place("Thigh" + side), feet[side][0]
        flat = np.hypot(*(hip - ankle)[:2])
        tops.append(ankle[2] + max(REACH**2 - flat**2, 0) ** 0.5 - hip[2])
    return min(tops)


def _change(pose, share, gait, height):
    feet = _feet(pose, gait)
    chest = pose["Chest"].copy()
    lean = np.degrees(np.arctan2(-turned(chest, UP)[1], turned(chest, UP)[2]))
    on_left, left_front = _hips(pose, share, gait, height)
    pose["Chest"] = euler(lean - gait.tall, gait.shoulders * left_front, gait.rock * on_left)
    pose["Spine"] = between(pose["Hips"], pose["Chest"], 0.45)
    pose.head(gait.chin, 0)

    moved = times(pose["Chest"], back(chest))
    for side, sign in (("L", 1), ("R", -1)):
        for bone in ARM:
            pose[bone + side] = times(moved, pose[bone + side])
        _arm(pose, side, sign, left_front * sign, gait)
        pose.leg(side, *feet[side])


def _arm(pose, side, sign, behind, gait):
    def turn(axis, degrees, bones):
        q = times(pose["Chest"], times(around(axis, degrees), back(pose["Chest"])))
        for bone in bones:
            pose[bone + side] = times(q, pose[bone + side])

    turn((0, 1, 0), gait.near * sign, ARM[1:])
    turn(LEFT, gait.hang + gait.swing * behind, ARM[1:])
    turn(LEFT, -gait.bend, ARM[2:])
    turn((0, 1, 0), -gait.out * sign, ARM[2:])


def _feet(pose, gait):
    """The ankle, the way of the knee and the turns of the foot, for each side."""
    feet = {}
    for side, sign in (("L", 1), ("R", -1)):
        ankle, ball = pose.place("Foot" + side), pose.place("Toes" + side)
        out = around(UP, gait.toes * sign)
        # The free foot goes around the other leg, and not through it. It does not go as high as in the library.
        free = min(max((ball[2] - 0.03) / 0.12, 0), 1)
        high = ball[2] - 0.45 * max(ball[2] - 0.045, 0)
        flatter = between(NONE, pose["Foot" + side], 1 - 0.35 * free)
        lift = times(flatter, back(pose["Foot" + side]))
        there = np.array((sign * (gait.foot + 0.022 * free), BALL[1] + (ball[1] - BALL[1]) * gait.step, high))
        knee = turned(around(UP, gait.toes * 0.6 * sign), FORWARD)
        feet[side] = (there + turned(times(out, lift), ankle - ball), knee, times(out, flatter), times(out, times(lift, pose["Toes" + side])))
    return feet
