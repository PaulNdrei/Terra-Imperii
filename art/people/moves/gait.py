"""How a person walks and runs. Clips of the library are the base, and a `Gait` gives them the way of one kind of person."""

from dataclasses import dataclass, replace

import numpy as np

from kit.clip import library
from kit.pose import BALL, SHIN, THIGH
from kit.skeleton import SCALE
from kit.turns import NONE, around, back, between, euler, times, turned

FORWARD, UP, LEFT = np.array((0, -1.0, 0)), np.array((0, 0, 1.0)), np.array((1.0, 0, 0))
ARM = ("Shoulder", "UpperArm", "LowerArm", "Hand", "Fingers", "Tips", "Thumb")
COUNT = 40  # moments of one turn of the walk of the library
MIDDLE = 0.815  # the height of the hips in a run
STEP = 1.3 * SCALE  # metres in one turn of it


@dataclass(frozen=True)
class Gait:
    """Degrees and metres. Each swing goes as far to one side as to the other."""

    step: float  # the length of the step, as a share of the one of the library. A person of the game goes 2.3 metres in a second, so a short step needs quick legs
    foot: float  # from the middle line to each foot
    toes: float = 5  # the toes point out
    sway: float = 0.02  # the hips go over the foot that stands
    drop: float = 2  # the hip of the free leg goes down
    turn: float = 4  # the hips turn with the leg
    shoulders: float = 7  # the shoulders turn against the hips
    rock: float = 0  # the chest leans over the foot that stands
    bounce: float = 1  # up and down, as a share of what the legs need
    knees: float = 0.992  # how straight the leg that stands is. 1 is a stick
    kick: float = 0.55  # how high the free foot goes, as a share of the library
    tall: float = 9  # the back is straighter than in the library. Below 0 it bends to the front
    chin: float = 5  # the head looks down
    swing: float = 0  # the arms swing more than in the library
    hang: float = 3  # the arms hang more to the back
    near: float = 0  # the arms hang nearer to the body
    bend: float = -10  # the elbows bend more
    out: float = 0  # the lower arms point away from the body
    stay: float = 1  # how long a foot stands, as a share of the library. Below 1 the ground goes by faster, with the same legs

    @property
    def ground(self):
        """The ground of one turn, as a share of the one of the library."""
        return self.step / self.stay


# Three walks for women and three for men: calm, quick, and one with weight. A person keeps one for life (`Manners.cs`).
WALKS = {
    "ManCalm": Gait(step=1.16, foot=0.100, toes=11, sway=0.012, drop=1.5, turn=3, shoulders=12, rock=3.5, swing=8, near=-3, bend=-16),
    "ManQuick": Gait(step=1.12, foot=0.080, toes=4, sway=0.008, drop=1, turn=6, shoulders=8, rock=1, bounce=0.7, tall=0, chin=2, swing=4, hang=6, near=4, bend=26),
    "ManHeavy": Gait(step=1.13, foot=0.135, toes=20, sway=0.040, drop=-1.5, turn=2, shoulders=15, rock=8.5, bounce=1.1, knees=0.985, tall=16, chin=3, swing=-1, hang=8, near=-14, bend=-4),
    "WomanCalm": Gait(step=1.18, foot=0.072, toes=2, sway=0.050, drop=10.5, turn=12.5, shoulders=5, rock=-1.5, bounce=0.8, tall=13, chin=1, swing=-7, hang=11, near=7, bend=-12, out=14),
    "WomanQuick": Gait(step=1.16, foot=0.070, toes=0, sway=0.028, drop=6, turn=9, shoulders=7, bounce=0.6, tall=4, chin=3, swing=-4, hang=9, near=9, bend=36, out=10),
    "WomanProud": Gait(step=1.20, foot=0.080, toes=6, sway=0.042, drop=8, turn=15, shoulders=10, rock=1.5, tall=19, chin=-4, swing=5, hang=13, near=2, bend=-22, out=5),
    "Child": Gait(step=1.04, foot=0.078, toes=3, sway=0.012, drop=3, turn=8, shoulders=14, rock=3, bounce=1.9, kick=1.0, tall=15, chin=-5, swing=17, hang=6, near=-8, bend=-12),
    "Old": Gait(step=1.26, foot=0.104, toes=14, sway=0.026, drop=2, turn=3, shoulders=4, rock=4.5, bounce=0.5, knees=0.965, kick=0.3, tall=-6, chin=8, swing=-11, hang=-6, near=4, bend=14),
}
RUNS = {
    "Man": Gait(step=0.58, foot=0.080, toes=5, sway=0.008, turn=5, shoulders=9, bounce=0.36, tall=10, near=8, hang=0, bend=0),
    "Woman": Gait(step=0.56, foot=0.082, toes=2, sway=0.022, drop=5, turn=10, shoulders=7, bounce=0.3, kick=0.75, tall=12, near=11, hang=4, bend=10, out=12),
    "Child": Gait(step=0.52, foot=0.075, sway=0.010, turn=8, shoulders=13, rock=3, bounce=0.5, kick=0.85, tall=11, chin=-2, swing=10, near=-4, hang=0, bend=-10),
    "Old": Gait(step=0.53, foot=0.090, toes=12, sway=0.020, turn=3, shoulders=4, rock=3, bounce=0.22, knees=0.975, kick=0.4, tall=-4, chin=6, swing=-12, near=8, hang=0, bend=0),
}


def brisk(gait):
    """The same walk on a road, where a person is much faster: upright, with a long step from the hips and more swing of the arms."""
    return replace(gait, step=max(gait.step * 1.02, 1.07), stay=0.73, tall=gait.tall + 3 if gait.tall < 0 else max(gait.tall, 10) + 1, swing=gait.swing + 5, bend=gait.bend + 6, bounce=gait.bounce * 0.6)


def walk(gait, base="Walk_Loop"):
    """Gives the change of one pose of a walk of the library. The left heel lands at 0, and the right one at 0.5."""
    raw, _ = library(base, 1.0)
    steady = _steady(raw)
    # Each foot has its own time: it stands a shorter part of the turn, and flies the rest.
    times_of = {side: _hasty(steady[side][1], gait.stay) for side in "LR"}

    def feet_at(share):
        return {side: (raw(times_of[side](share)), times_of[side](share)) for side in "LR"} if gait.stay != 1 else None

    limit = np.array([_highest(raw(i / COUNT), i / COUNT, gait, steady, feet_at(i / COUNT)) for i in range(COUNT)])
    near = np.arange(-6, 7)
    shares = np.exp(-((near / 1.8) ** 2))
    soft = sum(np.roll(limit, k) * w for k, w in zip(near, shares)) / shares.sum()
    soft = soft.mean() + (soft - soft.mean()) * gait.bounce
    heights = soft - max(0, (soft - limit).max())
    return lambda pose, share: _change(pose, share, gait, float(np.interp(share * COUNT, range(COUNT + 1), [*heights, heights[0]])), steady, feet_at(share))


def _steady(raw):
    """How far each foot must move at each moment, so that it goes back at one speed while it stands. The library is not exact."""
    result = {}
    for side in "LR":
        balls = np.array([raw(i / COUNT).place("Toes" + side) for i in range(COUNT)])
        down = balls[:, 2] < 0.0235
        first = next(i for i in range(COUNT) if down[i] and not down[i - 1])
        order = (np.arange(COUNT) + first) % COUNT
        count = int(np.argmin(down[order]))  # moments on the ground, one after the other
        even = STEP * np.arange(count) / COUNT
        move = even - balls[order[:count], 1]
        move -= move.mean()
        free = np.linspace(move[-1], move[0], COUNT - count + 2)[1:-1]  # on the way to the next step, it comes back
        shift = np.empty(COUNT)
        shift[order] = np.concatenate((move, free))
        result[side] = np.append(shift, shift[0]), (first / COUNT, count / COUNT)
    return result


def _hasty(stands, stay):
    """From the moment of the walk to the moment of the library for one foot, when the foot stands only `stay` of its time."""
    start, long = stands
    middle, before, after = start + long / 2, long / 2 * stay, long / 2

    def moment(share):
        far = (share - middle + 0.5) % 1 - 0.5  # from the middle of the time on the ground
        if abs(far) <= before:
            far = far / stay
        else:
            far = np.sign(far) * (after + (abs(far) - before) * (0.5 - after) / (0.5 - before))
        return float((middle + far) % 1)

    return moment


def run(gait):
    """The same for a run. Both feet fly for a moment, so the hips go up and down as in the library, only less."""

    def change(pose, share):
        height = MIDDLE + (pose.hips[2] - MIDDLE) * gait.bounce
        _change(pose, share, gait, min(height, _highest(pose, share, gait, None)), None)

    return change


def highest(pose, feet, knees):
    """How far the hips must go up, so that no leg is straighter than `knees`. Below 0, they must go down."""
    tops = []
    for side in "LR":
        hip, ankle = pose.place("Thigh" + side), feet[side][0]
        flat = np.hypot(*(hip - ankle)[:2])
        tops.append(ankle[2] + max(((THIGH + SHIN) * knees) ** 2 - flat**2, 0) ** 0.5 - hip[2])
    return min(tops)


def plant(pose, side, ankle, knee, foot_turn, toes_turn):
    """Brings the ankle exactly to its place. The shin of the rest pose leans a little, so one try misses by some centimetres."""
    goal = ankle
    for _ in range(4):
        pose.leg(side, goal, knee, foot_turn, toes_turn)
        goal = goal + ankle - pose.place("Foot" + side)


def turn_chest(pose, turn, side_bones=ARM):
    """Gives the chest a new turn. The arms and the shoulders go with it."""
    moved = times(turn, back(pose["Chest"]))
    pose["Chest"] = turn
    pose["Spine"] = between(pose["Hips"], turn, 0.45)
    for side in "LR":
        for bone in side_bones:
            pose[bone + side] = times(moved, pose[bone + side])


def turn_arm(pose, side, axis, degrees, first="UpperArm"):
    """Turns an arm around an axis of the chest, from this bone to the fingers."""
    q = times(pose["Chest"], times(around(axis, degrees), back(pose["Chest"])))
    for bone in ARM[ARM.index(first) :]:
        pose[bone + side] = times(q, pose[bone + side])


def leaning(pose):
    """The degrees that the chest leans to the front."""
    up = turned(pose["Chest"], UP)
    return float(np.degrees(np.arctan2(-up[1], up[2])))


def _hips(pose, share, gait, height):
    on_left = np.sin(2 * np.pi * share - 0.35)  # 1 when the body stands on the left leg
    left_front = np.cos(2 * np.pi * share)
    pose.hips = np.array((gait.sway * on_left, pose.hips[1], height))
    pose["Hips"] = euler(0, -gait.turn * left_front, -gait.drop * on_left)
    return on_left, left_front


def _highest(pose, share, gait, steady, own=None):
    pose = pose.copy()
    feet = _feet(pose, share, gait, steady, own)
    _hips(pose, share, gait, 0)
    return highest(pose, feet, gait.knees)


def _change(pose, share, gait, height, steady, own=None):
    feet = _feet(pose, share, gait, steady, own)
    lean = leaning(pose)
    on_left, left_front = _hips(pose, share, gait, height)
    turn_chest(pose, euler(lean - gait.tall, gait.shoulders * left_front, gait.rock * on_left))
    pose.head(gait.chin, 0)
    for side, sign in (("L", 1), ("R", -1)):
        turn_arm(pose, side, (0, 1, 0), gait.near * sign)
        turn_arm(pose, side, LEFT, gait.hang + gait.swing * left_front * sign)
        turn_arm(pose, side, LEFT, -gait.bend, "LowerArm")
        turn_arm(pose, side, (0, 1, 0), -gait.out * sign, "LowerArm")
        plant(pose, side, *feet[side])


def _feet(body, moment, gait, steady, own):
    """The ankle, the way of the knee and the turns of the foot, for each side. `own` gives a foot another moment than the body."""
    feet = {}
    for side, sign in (("L", 1), ("R", -1)):
        pose, share = own[side] if own else (body, moment)
        ankle, ball = pose.place("Foot" + side), pose.place("Toes" + side)
        exact = float(np.interp(share * COUNT, range(COUNT + 1), steady[side][0])) if steady else 0
        out = around(UP, gait.toes * sign)
        # The free foot goes around the other leg, and not through it.
        free = min(max((ball[2] - 0.03) / 0.12, 0), 1)
        high = ball[2] - (1 - gait.kick) * max(ball[2] - 0.045, 0)
        flatter = between(NONE, pose["Foot" + side], 1 - 0.78 * (1 - gait.kick) * free)
        lift = times(flatter, back(pose["Foot" + side]))
        there = np.array((sign * (gait.foot + 0.022 * free), BALL[1] + (ball[1] + exact - BALL[1]) * gait.step, high))
        knee = turned(around(UP, gait.toes * 0.6 * sign), FORWARD)
        feet[side] = (there + turned(times(out, lift), ankle - ball), knee, times(out, flatter), times(out, times(lift, pose["Toes" + side])))
    return feet
