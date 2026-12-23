"""The stance itself, the shield, a blow that stops on a shield, and the salute."""

import numpy as np

from kit.keys import wave

from .stance import ALL, ARMED, BOW, GRIP, READY, SPEAR, SWORD, act

# Behind the shield: lower, with the shield before the breast and the chin, and the weapon near the hip.
COVER = {
    "drop": 0.135, "bend": 15.0, "yaw": -14.0, "twist": -10.0, "look": 6.0, "y": 0.02,
    "guard": (0.05, -0.37, 1.11), "front": (0.05, -1, 0.10), "top": (0, 0.10, 1), "left_elbow": (0.9, 0.2, 0.1),
}  # fmt: skip
ARM = {
    SWORD: {"hand": (-0.31, -0.10, 1.03), "axis": (0.10, -0.93, 0.30)},
    SPEAR: {"hand": (-0.32, -0.08, 1.00), "axis": (0.09, -0.98, 0.14)},
}
HIGH = 75.0  # the grip of a shield that is up
HARD = {"drop": 0.150, "y": 0.085, "bend": 8.0, "twist": -18.0, "guard": (0.06, -0.27, 1.08), "front": (0.12, -1, 0.26), "top": (0, 0.26, 1)}


def breathing(seconds, deep=1.0):
    """The chest goes up and down, the weight moves a little, and the hands follow."""

    def change(state, t):
        breath = wave(t, seconds)
        state["bend"] += 0.9 * deep * breath
        state["drop"] += 0.005 * deep * breath
        state["x"] += 0.006 * deep * wave(t, seconds, shift=0.3)
        state["loose"] = 1.0

    return change


def ready(weapon):
    return act("Ready", 2.4, weapon, change=breathing(2.4), loop=True)


def shield(weapon):
    cover = READY[weapon] | COVER | ARM[weapon]

    def tremble(state, t):
        # Behind a shield nobody is calm: the eyes look left and right.
        breathing(2.0, 0.7)(state, t)
        state["loose"] = 0.0
        state["guard"] = np.asarray(state["guard"]) + (0, 0, -0.005 * wave(t, 2.0))
        state["face"] = 3.0 * wave(t, 2.0, shift=0.2)

    hold = act("HoldShield", 2.0, weapon, start=cover, end=cover, change=tremble, grip=(HIGH, HIGH), loop=True)
    # The blow pushes the shield to the body and the body to the back. The legs take it.
    blow = {part: [(0.0, cover[part]), (0.085, HARD[part]), (0.20, HARD[part])] for part in HARD}
    blow = {part: keys[1:] for part, keys in blow.items()}
    foot = READY[weapon]["right_foot"]
    blow["right_foot"] = [(0.09, (*foot[:4], 2)), (0.22, (*foot[:4], 2))]
    return [
        act("RaiseShield", 0.3, weapon, end=cover, grip=(GRIP, HIGH), guard=[(0.13, (0.14, -0.43, 1.02)), (0.25, (0.06, -0.42, 1.14))], hand=[(0.12, ARM[weapon]["hand"])], axis=[(0.12, ARM[weapon]["axis"])]),
        hold,
        act("LowerShield", 0.4, weapon, start=cover, grip=(HIGH, GRIP)),
        act("ShieldHit", 0.5, weapon, start=cover, end=cover, grip=(HIGH, HIGH), **blow),
    ]


def blocked(weapon):
    """The weapon meets a shield. It jumps back, and the arm and the body need a moment to hold it again."""
    # The arm is where a cut from the right meets the shield.
    meet = {
        SWORD: {"hand": (-0.18, -0.52, 1.17), "axis": (-0.12, -0.98, 0.10)},
        SPEAR: {"hand": (-0.32, -0.45, 1.11), "axis": (-0.06, -0.99, 0.08)},
    }[weapon]
    jump = {
        SWORD: ((-0.42, -0.24, 1.27), (-0.72, -0.42, 0.55)),
        SPEAR: ((-0.44, -0.18, 1.14), (-0.42, -0.86, 0.28)),
    }[weapon]
    start = meet | {"edge": (0.9, -0.2, -0.3), "yaw": 0.0, "twist": 6.0, "y": -0.05, "bend": 14.0, "drop": 0.115, "guard": (0.42, -0.04, 0.94), "front": (1.0, -0.14, 0.0), "left_elbow": (0.35, 1.0, 0.25)}
    foot = READY[weapon]["right_foot"]
    return act(
        "Blocked", 0.7, weapon, start=start,
        hand=[(0.03, meet["hand"]), (0.20, jump[0]), (0.30, jump[0])],
        axis=[(0.03, meet["axis"]), (0.18, jump[1]), (0.28, jump[1])],
        edge=[(0.30, (0.5, -0.6, -0.6))],
        yaw=[(0.04, 0), (0.22, -30), (0.32, -31)],
        twist=[(0.03, 6), (0.20, -20), (0.30, -20)],
        y=[(0.04, -0.05), (0.24, 0.07), (0.34, 0.07)],
        bend=[(0.22, -2), (0.30, -2)],
        right_foot=[(0.10, (*foot[:4], 24)), (0.26, (*foot[:4], 0))],
    )  # fmt: skip


def salute(weapon):
    """Straight up, with the weapon before the face, on the ground, or with the hand on the heart."""
    tall = {"drop": 0.030, "yaw": -8.0, "twist": 0.0, "bend": -2.0, "pitch": 0.0, "look": -4.0}
    hands = {
        SWORD: {"hand": (-0.09, -0.27, 1.22), "axis": (0.02, -0.06, 1), "edge": (0.2, -1, 0), "elbow": (-0.9, 0.1, -0.6)},
        SPEAR: {"hand": (-0.34, -0.22, 0.985), "axis": (0.0, 0.0, 1), "edge": (0, -1, 0), "elbow": (-0.8, 0.5, -0.8)},
        BOW: {"hand": (0.0, -0.20, 1.17), "axis": (0.35, 0.0, 0.95), "edge": (0.95, -0.15, -0.3), "elbow": (-1, 0.0, -0.45), "guard": (0.30, -0.22, 0.82)},
    }[weapon]
    keys = {part: [(0.55, value), (1.20, value)] for part, value in (tall | hands).items()}
    if weapon != BOW:
        # The shield goes aside first, so that the weapon can come to the middle.
        keys |= {"guard": [(0.30, (0.36, -0.16, 0.90)), (1.40, (0.36, -0.16, 0.90))], "front": [(0.30, (0.85, -0.5, 0)), (1.40, (0.85, -0.5, 0))]}
    keys["look"] = [(0.50, -4), (0.75, -4), (0.95, 12), (1.25, -2)]  # a short nod
    foot = READY[weapon]["right_foot"]
    keys["right_foot"] = [(0.5, (*foot[:4], 0)), (1.25, (*foot[:4], 0))]
    return act("Salute", 1.8, weapon, **keys)


def clips():
    made = [ready(weapon) for weapon in ALL]
    for weapon in ARMED:
        made += [*shield(weapon), blocked(weapon)]
    return made + [salute(weapon) for weapon in ALL]
