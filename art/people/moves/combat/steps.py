"""Steps in the stance, and the dodge. The legs never cross, so the fighter can answer at each moment.

The rules move the body over the ground at an even speed, and these feet stand still in the world. `way` is where the
person goes.
"""

import numpy as np

from kit.keys import wave

from .stance import ALL, act

WAYS = {"Front": (0.0, -1.0), "Back": (0.0, 1.0), "Left": (1.0, 0.0), "Right": (-1.0, 0.0)}
STEP, STEP_SECONDS = 0.58, 0.9
# `src/Sim/Combat/AttackTimes.cs` has the same numbers for the rules.
DODGE, DODGE_MS = 1.2, 600
LANDS = 0.55  # the part of a dodge when the first foot is on the ground again, for the sound


def _smooth(t):
    t = min(max(t, 0.0), 1.0)
    return t * t * (3 - 2 * t)


def _foot(state, name, way, metres, lift, heel=0.0):
    x, y, yaw, _, old = state[name]
    state[name] = (x + way[0] * metres, y + way[1] * metres, yaw, lift, old + heel)


def _swing(share, start, end):
    """How much of its way a foot has made, and how high it is, from 0 to 1."""
    part = min(max((share - start) / (end - start), 0.0), 1.0)
    return _smooth(part), np.sin(np.pi * part) ** 0.8 if 0 < part < 1 else 0.0


def step(end, weapon):
    way = WAYS[end]
    # The foot on that side goes first. It lands at the start of the clip, and the other one in the middle.
    first, second = ("left_foot", "right_foot") if end in ("Front", "Left") else ("right_foot", "left_foot")

    def change(state, t):
        share = t / STEP_SECONDS
        for name, start, stop in ((first, 0.58, 1.0), (second, 0.10, 0.50)):
            made, high = _swing(share, start, stop)
            middle = (1 - start - stop) / 2
            _foot(state, name, way, STEP * (made - share - middle), 0.050 * high, 6 * high if name == "left_foot" else 0)
        bounce = wave(t, STEP_SECONDS, 2, 0.05)
        state["drop"] += 0.018 + 0.018 * bounce
        state["x"] += way[0] * 0.014 * wave(t, STEP_SECONDS, shift=0.2)
        state["y"] += way[1] * 0.014 * wave(t, STEP_SECONDS, shift=0.2)
        state["twist"] += 5.0 * wave(t, STEP_SECONDS)
        state["side"] += -2.0 * way[0]
        state["bend"] += 2.0 * bounce
        state["loose"] = 0.9

    return act("Step" + end, STEP_SECONDS, weapon, change=change, loop=True, stride=STEP, way=way)


def dodge(end, weapon):
    """A low, fast jump of one step. The body leans to its way, and the back leg catches it."""
    way = WAYS[end]
    first, second = ("left_foot", "right_foot") if end in ("Front", "Left") else ("right_foot", "left_foot")
    seconds = DODGE_MS / 1000

    def change(state, t):
        share = t / seconds
        for name, start, stop in ((first, 0.10, LANDS), (second, 0.26, 0.74)):
            made, high = _swing(share, start, stop)
            _foot(state, name, way, DODGE * (made - share), 0.075 * high, 24 * high * (1 if name == second else 0.2))
        # The hips are late at the start and wait at the end.
        body = _smooth((share - 0.02) / 0.80)
        ahead = DODGE * (body - share)
        state["x"] += way[0] * ahead
        state["y"] += way[1] * ahead
        low = np.interp(share, [0, 0.14, 0.40, 0.68, 1.0], [0, 0.075, 0.045, 0.115, 0])
        state["drop"] += low
        lean = np.sin(np.pi * min(share / 0.72, 1.0))
        after = np.sin(np.pi * _smooth((share - 0.55) / 0.45))
        state["side"] += 13 * way[0] * lean - 6 * way[0] * after
        state["pitch"] += -way[1] * (11 * lean - 5 * after)
        state["bend"] += 7 * lean + 5 * after
        # The shield stays before the knees.
        x, y, z = state["guard"]
        state["guard"] = (x, y - 0.09 * low / 0.115 - 0.05 * lean, z + 0.05 * lean)
        state["loose"] = 1.0

    return act("Dodge" + end, seconds, weapon, change=change, stride=DODGE, way=way, facts={"milliseconds": DODGE_MS, "lands": LANDS})


def clips():
    return [made(end, weapon) for weapon in ALL for made in (step, dodge) for end in WAYS]

