"""What an animal does at one place: stand, listen, eat, lie down, rest and stand up."""

import numpy as np

from kit.clip import make

from .keys import build, mix, through
from .pose import LEGS

STAND = {
    "z": -0.006, "low": 4, "top": 2, "head": 2, "ears": 14, "back": 4, "lift": 3,
    "FL.y": -0.020, "FR.y": 0.060, "HL.y": 0.030, "HR.y": -0.035,
}  # fmt: skip
# The front legs open like scissors, and the weight goes forward.
GRAZE = {
    "z": -0.026, "pitch": 5, "bend": 5, "low": 88, "top": 104, "head": 58, "ears": 32, "back": -6, "lift": 5, "jaw": 4,
    "FL.y": -0.160, "FR.y": 0.060, "HL.y": 0.030, "HR.y": -0.035,
}  # fmt: skip
ALERT = {"z": 0.0, "pitch": -1.5, "low": -13, "top": -9, "head": -3, "ears": 0, "back": -8, "lift": 16}


def _nose(pose):
    long = 0.338 * pose.s.m.head * pose.s.tall
    return pose.on("Head", pose.s.rest["Head"] + np.array((0, -0.86, -0.62)) * long)


def graze_of(skeleton):
    """The numbers of an animal that eats: its lips are just over the ground, for each length of the neck."""
    low, high = -60.0, 40.0
    for _ in range(18):
        more = (low + high) / 2
        n = GRAZE | {"low": GRAZE["low"] + more * 0.6, "top": GRAZE["top"] + more * 0.35}
        low, high = (more, high) if _nose(build(skeleton, n))[2] > 0.030 * skeleton.tall else (low, more)
    return n


def wave(t, seconds, turns=1, shift=0.0):
    return float(np.sin(2 * np.pi * (t * turns / seconds + shift)))


def add(numbers, **more):
    return numbers | {name.replace("_", "."): numbers.get(name.replace("_", "."), 0) + value for name, value in more.items()}


def twitch(t, moments, long=0.16):
    """A quick flick at some moments, as against a fly."""
    return float(sum(np.exp(-(((t - at) / long) ** 2)) * np.sin((t - at) * 26) for at in moments))


def stand(skeleton, seconds=6.0):
    look = through([(0, {"turn": 0, "look": 0, "top": 0}), (1.3, {"turn": -10, "look": -8, "top": 3}), (2.9, {"turn": -9, "look": -7, "top": 2}), (4.0, {"turn": 7, "look": 6, "top": -2}), (5.2, {"turn": 5, "look": 5, "top": 0})], seconds)

    def at(t):
        breath = wave(t, seconds, 3)
        n = add(STAND, z=0.0022 * breath, bend=0.5 * breath, x=0.004 * wave(t, seconds), earL=26 * twitch(t, (1.9, 4.6)), earR=22 * twitch(t, (0.7, 3.4)), wag=30 * twitch(t, (2.5, 2.9)), **look(t))
        n |= {"jaw": 2.2 * max(wave(t, seconds, 8), 0), "grind": 2.5 * wave(t, seconds, 8, 0.2)}
        return build(skeleton, n)

    return make("Stand", seconds, at)


def listen(skeleton, seconds=5.0):
    """The head is high and still. Only the ears turn, one after the other, and then the head goes where they point."""
    keys = through([
        (0.0, {"turn": 0, "look": 0, "earL": 0, "earR": 0, "lean": 0}), (0.8, {"turn": 0, "look": 2, "earL": 0, "earR": 58}), (1.5, {"turn": 0, "look": 0, "earL": 40, "earR": 62}),
        (1.9, {"turn": -20, "look": -24, "earL": 0, "earR": 8, "lean": 0}), (3.1, {"turn": -21, "look": -25, "earL": 48, "earR": 0, "lean": 5}), (3.6, {"turn": 14, "look": 20, "earL": 6, "earR": 0, "lean": 0}),
        (4.5, {"turn": 15, "look": 18, "earL": 0, "earR": 30}),
    ], seconds)  # fmt: skip

    def at(t):
        return build(skeleton, add(STAND | ALERT, z=0.0016 * wave(t, seconds, 3), wag=24 * twitch(t, (2.4,)), **keys(t)))

    return make("Listen", seconds, at)


def _eating(skeleton):
    base = graze_of(skeleton)

    def at(t, seconds):
        # The lips take the grass, and each some bites the head pulls it off.
        pull = max(wave(t, seconds, 6), 0) ** 3
        sweep = wave(t, seconds)
        n = add(base, turn=9 * sweep, look=7 * sweep, low=-3.0 * pull, top=-1.5 * pull, head=-7 * pull + 2 * wave(t, seconds, 2), x=0.006 * sweep, z=0.002 * wave(t, seconds, 3),
                earL=30 * twitch(t, (1.4, 5.0)) + 8 * sweep, earR=26 * twitch(t, (2.9,)) - 8 * sweep, wag=34 * twitch(t, (0.9, 1.3, 4.1)))  # fmt: skip
        return n | {"jaw": 5 + 5 * wave(t, seconds, 15), "grind": 3 * wave(t, seconds, 15, 0.25)}

    return at


def eat(skeleton, seconds=6.0):
    at = _eating(skeleton)
    return make("Eat", seconds, lambda t: build(skeleton, at(t, seconds)))


def _between(skeleton, name, seconds, start, end, foot):
    """The neck goes from one place to another, and one front foot makes a small step."""

    def at(t):
        s = t / seconds
        soft = s * s * (3 - 2 * s)
        quick = np.clip(s / 0.72, 0, 1)
        moved = quick * quick * (3 - 2 * quick)
        n = mix(start, end, soft)
        n[f"{foot}.y"] = start[f"{foot}.y"] * (1 - moved) + end[f"{foot}.y"] * moved
        for number, leg in enumerate(LEGS):
            flight = np.sin(np.pi * quick) if leg == foot else 0
            n[f"{leg}.z"] = 0.035 * max(flight, 0)
            n[f"{leg}.fold"] = 26 * max(flight, 0)
        return build(skeleton, n)

    return make(name, seconds, at, loop=False)


def lower(skeleton):
    return _between(skeleton, "Lower", 1.25, STAND, _eating(skeleton)(0, 6.0), "FL")


def raise_(skeleton):
    return _between(skeleton, "Raise", 0.85, _eating(skeleton)(0, 6.0), STAND, "FL")


