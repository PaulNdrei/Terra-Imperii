"""Stand, walk, rest and feel. Many of these begin with a clip of the Universal Animation Library."""

import numpy as np

from kit.clip import blend, library, make
from kit.keys import Tracks, wave
from kit.pose import BALL, Pose
from kit.skeleton import SCALE
from kit.turns import around, back, euler, times, turned

STRIDE = 1.3 * SCALE  # metres in one turn of the walks of the library
RUN = 4.911 * SCALE
POLE = (0.30, 0.04, 0.80)  # to the side, to the back and to the top, from the feet
FORWARD, UP = np.array((0, -1.0, 0)), np.array((0, 0, 1.0))


def relax(pose, narrow=0.62, arms=9.0):
    """The library stands like a hero. This puts the feet and the arms nearer to the body."""
    ankles = {side: (pose.place("Foot" + side), pose["Foot" + side].copy(), pose["Toes" + side].copy()) for side in "LR"}
    for side, sign in (("L", 1), ("R", -1)):
        ankle, foot, toes = ankles[side]
        inside = around(UP, -14 * sign * (1 - narrow) / 0.4)
        ankle = ankle * (narrow, 1, 1)
        foot, toes = times(inside, foot), times(inside, toes)
        pose.leg(side, ankle, turned(foot, FORWARD) + FORWARD * 0.4, foot, toes)
        lower_arms(pose, side, arms)
    head_up(pose)


def head_up(pose, degrees=8):
    """The people of the library look at the ground, and that looks sad."""
    lift = around((1, 0, 0), -degrees)
    pose["Head"] = times(times(pose["Chest"], times(lift, back(pose["Chest"]))), pose["Head"])
    pose["Neck"] = times(times(pose["Chest"], times(around((1, 0, 0), -degrees / 2), back(pose["Chest"]))), pose["Neck"])


def lower_arms(pose, side, degrees):
    sign = 1 if side == "L" else -1
    turn = times(pose["Chest"], times(around((0, 1, 0), degrees * sign), back(pose["Chest"])))
    for bone in ("UpperArm", "LowerArm", "Hand", "Fingers", "Tips", "Thumb"):
        pose[bone + side] = times(turn, pose[bone + side])


def longer(pose, share):
    """Longer steps: the feet go farther to the front and to the back."""
    for side in "LR":
        ankle, ball = pose.place("Foot" + side), pose.place("Toes" + side)
        foot, toes = pose["Foot" + side].copy(), pose["Toes" + side].copy()
        ankle[1] += (ball[1] - BALL[1]) * (share - 1)
        pose.leg(side, ankle, FORWARD, foot, toes)


def _walk(pose, _):
    pose.hips[2] -= 0.018
    head_up(pose)
    longer(pose, 1.18)
    for side in "LR":
        lower_arms(pose, side, 7)


def carry_arms(pose, sway=0.0):
    """Both arms under a load in front of the belly."""
    chest = pose["Chest"]
    base = pose.on("Chest", (0, -0.315, 0.985 + sway))
    upright = times(euler(yaw=0), chest)
    pose.load = (base, upright)
    for side, sign in (("L", 1), ("R", -1)):
        hand = base + turned(upright, (0.165 * sign, -0.035, 0.035))
        pose.touch(side, hand, turned(chest, (-0.42 * sign, -0.80, 0.05)), turned(chest, (-0.75 * sign, 0.35, 0.75)), elbow=turned(chest, (0.75 * sign, 0.75, -0.8)), curl=48)


def carry_shoulder(pose):
    """The load is on the right shoulder. The right hand holds it, and the head makes room."""
    chest = pose["Chest"]
    base = pose.on("Chest", (-0.200, 0.030, 1.385))
    pose.load = (base, chest)
    hand = base + turned(chest, (-0.100, -0.185, 0.115))
    pose.touch("R", hand, turned(chest, (0.25, -0.35, 0.9)), turned(chest, (0.95, 0.1, -0.1)), elbow=turned(chest, (-0.75, -0.65, -0.7)), curl=40, shrug=0.12)
    pose["Head"] = times(pose["Chest"], euler(-2, 4, 15))
    pose["Neck"] = times(pose["Chest"], euler(0, 2, 8))


def tool_on_shoulder(pose):
    """A long tool lies on the right shoulder with its head behind."""
    chest = pose["Chest"]
    spot = pose.on("Chest", (-0.150, -0.175, 1.255))
    axis = turned(chest, (-0.10, 0.80, 0.52))
    blade = turned(chest, (-0.25, 0.45, -0.85))
    pose.tool_at(spot + axis * 0.10, axis, blade)
    pose.hold("R", spot, axis, reach=turned(chest, (0.30, -0.45, 0.85)), elbow=turned(chest, (-0.65, 0.25, -1)), shrug=0.05)


def hold_poles(pose, sway=0.0):
    """Both hands at the poles of a cart, beside the hips. `CartMesh` in the game has the poles at the same place."""
    for side, sign in (("L", 1), ("R", -1)):
        pose.hold(side, (POLE[0] * sign, POLE[1], POLE[2] + sway), (0, -1, 0), reach=(0.12 * sign, 0.1, -1), elbow=(0.5 * sign, 1, 0))


def _with(base, seconds, change):
    pose_at, _ = library(base, seconds, change)
    return pose_at


def lean(pose, side=0.0, bend=0.0):
    """Turns the back and the arms, and leaves the legs."""
    turn = euler(bend, 0, side)
    for name in ("Spine", "Chest", "Neck", "Head", *(b + s for s in "LR" for b in ("Shoulder", "UpperArm", "LowerArm", "Hand", "Fingers", "Tips", "Thumb"))):
        pose[name] = times(turn if name != "Spine" else euler(bend / 2, 0, side / 2), pose[name])


def walks():
    def shoulder(pose, share):
        _walk(pose, share)
        lean(pose, side=4, bend=3)
        carry_shoulder(pose)

    def tool(pose, share):
        _walk(pose, share)
        tool_on_shoulder(pose)

    def arms(pose, share):
        longer(pose, 1.05)
        lean(pose, bend=5)
        pose.head(-3, 0)
        carry_arms(pose, 0.006 * wave(share, 1, 2))

    def pull(pose, share):
        longer(pose, 0.92)
        lean(pose, bend=11)
        pose.head(1, 0)
        hold_poles(pose)

    def run(pose, _):
        longer(pose, 0.6)
        for side in "LR":
            lower_arms(pose, side, 10)

    seconds = 1.33
    stride = STRIDE * 1.18
    return [
        make("Walk", seconds, _with("Walk_Loop", seconds, _walk), stride=stride),
        make("WalkTool", seconds, _with("Walk_Loop", seconds, tool), stride=stride),
        make("CarryShoulder", seconds, _with("Walk_Loop", seconds, shoulder), stride=stride),
        make("CarryArms", 1.6, _with("Walk_Carry_Loop", 1.6, arms), stride=STRIDE * 1.05),
        make("Pull", 1.5, _with("Walk_Loop", 1.5, pull), stride=STRIDE * 0.92),
        make("Run", 0.72, _with("Jog_Fwd_Loop", 0.72, run), stride=RUN * 0.6),
    ]


def idles():
    def stand(pose, share):
        relax(pose)
        look = 7 * wave(share, 1) + 4 * wave(share, 1, 2, 0.2)
        pose["Head"] = times(around(UP, look), pose["Head"])

    def fold(pose, _):
        relax(pose, arms=0)

    def talk(pose, _):
        relax(pose, arms=4)

    def with_arms(pose, share):
        stand(pose, share)
        lean(pose, bend=-4)
        carry_arms(pose)

    def with_tool(pose, share):
        stand(pose, share)
        tool_on_shoulder(pose)

    def with_poles(pose, share):
        stand(pose, share)
        hold_poles(pose)

    def with_shoulder(pose, share):
        stand(pose, share)
        lean(pose, side=4)
        carry_shoulder(pose)

    return [
        make("Idle", 3.0, _with("Idle_Loop", 3.0, stand)),
        make("IdleFold", 3.0, _with("Idle_FoldArms_Loop", 3.0, fold)),
        make("Talk", 2.93, _with("Idle_Talking_Loop", 2.93, talk)),
        make("IdleTool", 3.0, _with("Idle_Loop", 3.0, with_tool)),
        make("HoldPoles", 3.0, _with("Idle_Loop", 3.0, with_poles)),
        make("HoldArms", 3.0, _with("Idle_Loop", 3.0, with_arms)),
        make("HoldShoulder", 3.0, _with("Idle_Loop", 3.0, with_shoulder)),
    ]


def sitting():
    sit_at, _ = library("Sitting_Idle_Loop", 3.0, lambda pose, _: None)

    def sit(t):
        pose = sit_at(t)
        pose["Head"] = times(around(UP, 8 * wave(t, 3)), pose["Head"])
        return pose

    k = Tracks(2.8, True, up=[(0.0, 0.0), (0.35, 0.0), (0.95, 1.0), (1.45, 1.0), (2.05, 0.0)], bow=[(0.3, 2), (0.95, 9), (1.45, 7), (2.1, 2)])

    def eat(t):
        pose = sit_at(t * 3 / 2.8)
        chew = 1.6 * wave(t, 0.40) if t > 1.5 or t < 0.4 else 0
        chest = pose["Chest"]
        pose["Head"] = times(chest, euler(k.bow(t) + chew + 6))
        low, high = pose.on("Chest", (-0.10, -0.30, 1.00)), pose.on("Head", (-0.022, -0.215, 1.475))
        up = k.up(t)
        spot = low + (high - low) * up + turned(chest, (0, -0.05 * np.sin(np.pi * up), 0))
        axis = turned(chest, np.array((0.9, -0.2, 0.45)) * (1 - up) + np.array((0.55, 0.15, 0.85)) * up)
        pose.hold("R", spot, axis, reach=turned(chest, (0.45, -0.65, 0.5)), elbow=turned(chest, (-0.6, 0.2, -1)), curl=80)
        return pose

    return [make("Sit", 3.0, sit), make("Eat", 2.8, eat)]


def _lying(t):
    """On the back, with the head to the back of the place and the hands on the belly."""
    breath = 0.5 + 0.5 * wave(t, 4.2)
    pose = Pose()
    pose.hips = np.array((0.0, 0.02, 0.135))
    flat = euler(-90)
    for name in ("Hips", "Spine", "Chest"):
        pose[name] = flat
    pose["Spine"] = times(euler(-90 + 1.0 * breath), euler())
    pose["Chest"] = euler(-88 + 2.0 * breath)
    pose["Head"] = times(around(UP, 0), times(euler(-80), around(UP, 28)))
    pose["Neck"] = euler(-82, 0, 0)
    for side, sign in (("L", 1), ("R", -1)):
        pose["Shoulder" + side] = pose["Chest"]
        toes = euler(-78, 14 * sign)
        high = 0.10 if side == "R" else 0.0
        ankle = np.array((0.115 * sign, -0.72 + high * 1.6, 0.075))
        pose.leg(side, ankle, (0.35 * sign, -0.1, 1), times(around(UP, 12 * sign), euler(-82 + high * 200)))
        hand = pose.on("Chest", (0.055 * sign, -0.150 - 0.012 * breath, 1.02 if side == "L" else 0.96))
        pose.touch(side, hand, (-0.9 * sign, 0.25, -0.12), (0, 0, -1), elbow=(1.0 * sign, 0.1, -0.35), curl=18)
        del toes
    return pose


def cheer():
    k = Tracks(
        1.2, True,
        drop=[(0.0, 0.085), (0.26, -0.05), (0.40, -0.075), (0.56, -0.02), (0.72, 0.075), (0.92, 0.03)],
        heel=[(0.0, 0), (0.22, 32), (0.42, 38), (0.60, 14), (0.72, 0)],
        lift=[(0.0, 0), (0.24, 0.0), (0.40, 0.055), (0.58, 0.0)],
        hand=[(0.0, 0.0), (0.34, 1.0), (0.55, 0.92), (0.80, 0.15)],
        bend=[(0.0, 10), (0.36, -8), (0.75, 7)],
        look=[(0.0, 0), (0.36, -20), (0.8, -6)],
    )  # fmt: skip

    def pose_at(t):
        pose = Pose()
        pose.body(drop=k.drop(t), bend=k.bend(t), look=k.look(t), side=3 * wave(t, 1.2), face=5 * wave(t, 1.2))
        up = k.hand(t)
        for side, sign in (("L", 1), ("R", -1)):
            pose.foot(side, 0.125 * sign, BALL[1], yaw=12 * sign, heel=k.heel(t), z=k.lift(t))
            low, high = np.array((0.27 * sign, -0.24, 1.18)), np.array((0.27 * sign, -0.10, 1.86 if side == "R" else 1.80))
            point = low + (high - low) * up - (0, 0, k.drop(t))
            pose.hold(side, point, (-0.7 * sign, -0.35, 0.25), reach=(0.1 * sign, -0.25 * (1 - up), 1), elbow=(1.0 * sign, -0.2, -0.6 * up - 0.3), curl=95)
        return pose

    return make("Cheer", 1.2, pose_at)


def die():
    fall_at, seconds = library("Death01")

    def pose_at(t):
        pose = fall_at(t)
        if t < 0.3:
            relaxed = fall_at(t)
            relax(relaxed)
            pose = blend(relaxed, pose, t / 0.3)
        return pose

    return make("Die", seconds, pose_at, loop=False)


def clips():
    return [*idles(), *walks(), *sitting(), make("Sleep", 4.2, _lying), cheer(), die()]
