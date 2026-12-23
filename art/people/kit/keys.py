"""Curves through keys. A key is (time, value) or (time, value, "hit")."""

import numpy as np


class Track:
    """A smooth curve that never goes past its keys. A "hit" arrives at full speed and stops at once."""

    def __init__(self, keys, loop=None):
        times = [key[0] for key in keys]
        values = [np.atleast_1d(np.asarray(key[1], float)) for key in keys]
        hits = [len(key) > 2 and key[2] == "hit" for key in keys]
        self.single = np.ndim(keys[0][1]) == 0
        self.loop = loop
        if loop:
            if times[-1] < loop + times[0]:
                times, values, hits = [*times, times[0] + loop], [*values, values[0]], [*hits, hits[0]]
            # One more key at each end makes the seam smooth.
            times = [times[-2] - loop, *times, times[1] + loop]
            values = [values[-2], *values, values[1]]
            hits = [hits[-2], *hits, hits[1]]
        self.times, self.values = np.array(times), np.array(values)
        steps = np.diff(self.times)
        slopes = np.diff(self.values, axis=0) / steps[:, None]
        tangents = np.zeros_like(self.values)
        for i in range(1, len(times) - 1):
            a, b = slopes[i - 1], slopes[i]
            w1, w2 = 2 * steps[i] + steps[i - 1], steps[i] + 2 * steps[i - 1]
            same = a * b > 0
            tangents[i][same] = (w1 + w2) / (w1 / a[same] + w2 / b[same])
        self.leave, self.arrive = tangents, tangents.copy()
        for i, hit in enumerate(hits):
            if hit and i > 0:
                self.arrive[i] = slopes[i - 1] * 2.2
                self.leave[i] = 0

    def __call__(self, t):
        if self.loop:
            first = self.times[1]
            t = first + (t - first) % self.loop
        t = min(max(t, self.times[0]), self.times[-1])
        i = min(int(np.searchsorted(self.times, t, side="right")) - 1, len(self.times) - 2)
        step = self.times[i + 1] - self.times[i]
        u = (t - self.times[i]) / step
        value = (
            (1 + 2 * u) * (1 - u) ** 2 * self.values[i]
            + u * (1 - u) ** 2 * step * self.leave[i]
            + u * u * (3 - 2 * u) * self.values[i + 1]
            + u * u * (u - 1) * step * self.arrive[i + 1]
        )
        return float(value[0]) if self.single else value


class Tracks:
    """Some tracks with one length: `Tracks(2, loop=True, drop=[...], bend=[...])`."""

    def __init__(self, seconds, loop, **keys):
        self.tracks = {name: Track(value, seconds if loop else None) for name, value in keys.items()}

    def at(self, t, *names):
        """The values of these names, or of all of them, for `Pose.body(**values)`."""
        return {name: self.tracks[name](t) for name in names or self.tracks}

    def __getattr__(self, name):
        return self.tracks[name]


def wave(t, seconds, turns=1, shift=0.0):
    return float(np.sin(2 * np.pi * (t * turns / seconds + shift)))
