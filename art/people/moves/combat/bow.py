"""The bow: take an arrow from the back, draw, aim and release.

The right hand holds the end of the arrow, so the arrow is the tool of these clips. `arrow` and `string` say from which
share of the clip the hand has each of them.
"""

import numpy as np

from kit.keys import wave
from kit.turns import unit

from .stance import BOW, act

# The rules read the same numbers: the draw is the wind up, and the arrow leaves in the first part of the release.
TIMES = (1400, 100, 600)
SHOULDER = {"yaw": -62.0, "twist": -14.0, "bend": -2.0, "pitch": 0.0, "drop": 0.060, "look": 0.0, "side": 0.0}
UPRIGHT = {"front": (1, 0.0, 0.0), "top": (0, 1, 0)}  # the string looks to the archer, and the thumb is up
HAND = (0.055, -0.555, 1.33)  # of the bow, at full draw
CHEEK = np.array((-0.030, 0.030, 1.385))  # the fingers with the string
NOCK = np.array((0.050, -0.345, 1.28))  # where the arrow meets the string, before the draw


def _aim(point, target=HAND):
    """The arrow goes from the fingers over the hand that holds the bow."""
    return np.asarray(target, float) + (-0.012, 0, 0.045) - point


FULL = SHOULDER | UPRIGHT | {
    "guard": HAND, "hand": CHEEK, "axis": tuple(unit(_aim(CHEEK))), "edge": (0.55, -0.1, -0.8), "elbow": (-0.55, 0.8, 0.10),
}  # fmt: skip


def draw():
    low = (0.055, -0.52, 1.24)
    return act(
        "Draw", TIMES[0] / 1000, BOW, end=FULL, facts={"arrow": 0.33, "string": 0.60, "times": TIMES},
        # Over the shoulder to the quiver, back with the arrow, and then the big muscles of the back pull.
        hand=[(0.14, (-0.36, -0.22, 1.18)), (0.26, (-0.35, -0.08, 1.46)), (0.40, (-0.21, 0.13, 1.51)), (0.47, (-0.20, 0.15, 1.48)), (0.57, (-0.28, 0.06, 1.62)), (0.68, (-0.26, -0.18, 1.52)), (0.82, NOCK), (0.90, NOCK), (1.30, CHEEK)],
        axis=[(0.14, (0.05, -0.30, 0.95)), (0.26, (0.0, 0.95, 0.30)), (0.40, (0.12, 0.30, -0.94)), (0.47, (0.12, 0.30, -0.94)), (0.57, (0.0, 0.95, -0.10)), (0.68, (0.0, 0.10, 1.0)), (0.82, unit(_aim(NOCK, low))), (0.90, unit(_aim(NOCK, low))), (1.30, FULL["axis"])],
        edge=[(0.14, (0.1, -0.95, -0.3)), (0.26, (0.1, -0.30, 0.95)), (0.40, (0.35, 0.93, 0.1)), (0.47, (0.35, 0.93, 0.1)), (0.57, (0.2, 0.1, 0.97)), (0.68, (0.2, -0.97, 0.1)), (0.82, FULL["edge"])],
        elbow=[(0.14, (-0.8, 0.3, -0.5)), (0.27, (-0.9, -0.4, 0.3)), (0.40, (-0.6, -0.8, 0.5)), (0.50, (-0.6, -0.8, 0.5)), (0.80, (-0.9, 0.2, -0.4)), (1.30, FULL["elbow"])],
        guard=[(0.45, (0.10, -0.46, 1.10)), (0.80, low), (0.92, low), (1.28, HAND)],
        front=[(0.45, (1, -0.1, 0)), (0.75, UPRIGHT["front"])],
        top=[(0.45, (0.1, 0.9, 0.25)), (0.75, UPRIGHT["top"])],
        yaw=[(0.38, -26), (0.50, -27), (0.84, -54), (1.25, -62)],
        twist=[(0.38, -4), (0.50, -4), (0.84, -8), (1.30, -14)],
        bend=[(0.40, 3), (0.80, 5), (1.30, -2)],
        look=[(0.45, 2), (0.80, 12), (1.10, 0)],
    )  # fmt: skip


def aim():
    def tremble(state, t):
        breath = wave(t, 2.0)
        state["bend"] += 0.35 * breath
        state["guard"] = np.asarray(HAND) + (0.002 * wave(t, 2.0, 3), 0, 0.003 * breath)
        state["hand"] = CHEEK + (0, 0.002 * wave(t, 2.0, 2), 0.001 * breath)

    return act("Aim", 2.0, BOW, start=FULL, end=FULL, change=tremble, loop=True, facts={"arrow": 0.0, "string": 0.0})


def release():
    """The hand opens and goes on to the back. The bow falls forward in the open fingers, and then the arms come down."""
    free = (-0.16, 0.10, 1.38)
    return act(
        "Release", (TIMES[1] + TIMES[2]) / 1000, BOW, start=FULL,
        hand=[(0.09, free), (0.26, (-0.19, 0.10, 1.35))],
        axis=[(0.10, (-0.3, -0.7, 0.6)), (0.26, (-0.3, -0.7, 0.5))],
        elbow=[(0.10, (-0.5, 0.9, 0.0)), (0.30, (-0.6, 0.8, -0.2))],
        guard=[(0.06, (0.055, -0.575, 1.335)), (0.22, (0.055, -0.565, 1.315))],
        front=[(0.10, (1, 0, 0)), (0.24, (1, 0, 0.0))],
        top=[(0.05, (0, 1, 0)), (0.22, (0, 0.93, 0.36))],
        yaw=[(0.26, -62)], twist=[(0.09, -17), (0.26, -16)], look=[(0.26, 0)],
    )  # fmt: skip


def clips():
    return [draw(), aim(), release()]
