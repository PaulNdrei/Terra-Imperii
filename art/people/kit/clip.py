"""A clip: the poses of one animation, 30 in each second."""

from pathlib import Path

import numpy as np

from .pose import Pose
from .skeleton import INDEX, NAMES, OFFSET, PARENT
from .turns import back, times, turned, unit

FPS = 30
LIBRARY = Path(__file__).resolve().parents[1] / "clips" / "library.npz"
_library = None


class Clip:
    """`stride` is the ground in metres that one turn of a walk covers. It is 0 for the others."""

    def __init__(self, name, poses, loop=True, stride=0.0, strikes=False):
        self.name, self.poses, self.loop, self.stride, self.strikes = name, poses, loop, stride, strikes
        self.way = (0.0, -1.0)  # where the person goes in a walk
        self.facts = {}  # what else the game must know, such as the times of an attack

    def of(self, who):
        """This clip is the way of one kind of person. The others of the same kind have the same `kind`."""
        self.facts |= {"kind": self.name, "who": who}
        self.name += who
        return self

    @property
    def seconds(self):
        return (len(self.poses) - 1) / FPS

    def hit(self):
        """The share of a stroke where the head of the tool stops at once, measured on the poses."""
        heads = []
        for pose in self.poses[:-1]:
            place, turn = pose.tool_frame()
            heads.append(place + turned(turn, (0, 0, 0.3)))
        steps = [float(np.linalg.norm(b - a)) for a, b in zip(heads, heads[1:] + heads[:1])]
        return max(range(len(steps)), key=lambda i: steps[i - 1] - steps[i]) / len(steps)


def make(name, seconds, pose_at, loop=True, stride=0.0, start=0.0, strikes=False):
    """`pose_at(t)` gives the pose at a time in seconds. The last pose of a loop is the first one again.

    A loop can begin at another time: a clip that strikes begins with its hit, because the game counts the hits.
    """
    count = round(seconds * FPS)

    def at(i):
        return (start + seconds * (i % count) / count) % seconds if loop else seconds * i / count

    return Clip(name, [pose_at(at(i)) for i in range(count + 1)], loop, stride, strikes)


def library(name, seconds=None, change=None):
    """A clip of the library as a function of the time. `change(pose, share)` can move a part of the body."""
    global _library
    if _library is None:
        with np.load(LIBRARY) as file:
            _library = {key: file[key].astype(float) for key in file.files}
    turns, hips = _library[f"{name}.turns"], _library[f"{name}.hips"]
    last = len(hips) - 1
    seconds = seconds or last / FPS

    def pose_at(t):
        spot = min(max(t / seconds, 0), 1) * last
        i = min(int(spot), last - 1)
        share = spot - i
        a, b = turns[i], turns[i + 1]
        b = np.where((a * b).sum(1, keepdims=True) < 0, -b, b)
        pose = Pose()
        pose.turn = np.array([unit(q) for q in a * (1 - share) + b * share])
        pose.hips = hips[i] * (1 - share) + hips[i + 1] * share
        for side in "LR":
            pose.rest(side)
        if change:
            change(pose, t / seconds)
        return pose

    return pose_at, seconds


def local(pose):
    """What the file holds: the turn of each bone from its parent, and the places of the bones that move."""
    turns = np.empty((len(NAMES), 4))
    tool_place, tool_turn = pose.tool_frame()
    pose["Tool"] = tool_turn
    load_place, load_turn = pose.load or (pose.on("Chest", (0, -0.3, 1.1)), pose["Chest"])
    pose["Load"] = load_turn
    for i, parent in enumerate(PARENT):
        turns[i] = unit(times(back(pose.turn[parent]), pose.turn[i])) if parent >= 0 else unit(pose.turn[i])
    places = {i: OFFSET[i] for i in range(len(NAMES))}
    places[0] = pose.hips
    for name, place in (("Tool", tool_place), ("Load", load_place)):
        parent = NAMES[PARENT[INDEX[name]]]
        places[INDEX[name]] = turned(back(pose[parent]), place - pose.place(parent))
    return turns, places


def blend(a, b, share):
    """A pose between two others."""
    from .turns import between

    pose = a.copy()
    pose.turn = np.array([between(p, q, share) for p, q in zip(a.turn, b.turn)])
    pose.hips = a.hips * (1 - share) + b.hips * share
    return pose
