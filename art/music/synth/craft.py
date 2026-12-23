"""The work of the farm, the mill, the bakery and the well, and the goods that hands put down."""

import numpy as np

from .dsp import RATE, add, bell, fade, high_pass, loop_noise, low_pass, seconds, shape_spectrum, wander
from .nature import _tide
from .percussion import burst, join
from .work import _crumbs, _later, _struck


def _hiss(rng, length: float, center: float, width: float, rise: float, fall: float) -> np.ndarray:
    """Noise that grows and goes away, such as cloth, straw or a hand that slides."""
    count = seconds(length)
    time = np.arange(count) / RATE
    noise = shape_spectrum(rng.normal(0, 1, count), lambda f: bell(f, center, width) * low_pass(f, 7000))
    shape = np.where(time < rise, np.sin(np.pi / 2 * time / rise) ** 2, np.exp(-(time - rise) / fall))
    noise = noise * shape * (1 + 0.45 * wander(rng, count, 45))
    return fade(noise / np.max(np.abs(noise)), 0.003, 0.04)


def _bubble(rng, freq: float, rise: float = 1.0) -> np.ndarray:
    """Air that closes in water. The pitch goes up a little."""
    decay = 0.09 * freq**0.75 * rng.uniform(0.7, 1.3)
    time = np.arange(seconds(min(5 / decay, 0.3))) / RATE
    return fade(np.sin(2 * np.pi * freq * (time + rise * time**2)) * np.exp(-decay * time), 0.002, 0.01)


def sickle(rng) -> np.ndarray:
    """A curved blade goes through dry stalks: a rising swish, many small cuts, and a light ring at the end."""
    length = 0.42
    total = 0.55 * _hiss(rng, length, 2300, 0.9, 0.27, 0.035)
    for _ in range(26):
        # The blade meets more and more stalks until the end of its way.
        at = 0.30 * rng.uniform(0, 1) ** 0.55
        stalk = burst(rng, 0.02, rng.uniform(0.0015, 0.004), rng.uniform(1100, 3400), 0.6)
        add(total, fade(stalk, 0.0006, 0.005) * rng.uniform(0.12, 0.5) * (0.4 + 2 * at), seconds(at))
    blade = _struck(rng, [2950, 4310], [1, 0.4], [38, 55], 0.14)
    add(total, 0.06 * blade, seconds(0.28))
    return fade(total, 0.004, 0.05)


def seeds(rng) -> np.ndarray:
    """The hand opens, and the grain falls on loose earth as a short rain."""
    total = np.zeros(seconds(0.62))
    add(total, 0.10 * _hiss(rng, 0.2, 1500, 0.8, 0.07, 0.04), 0)
    for _ in range(int(rng.integers(55, 75))):
        at = np.clip(rng.normal(0.27, 0.085), 0.08, 0.52)
        grain = burst(rng, 0.025, rng.uniform(0.0015, 0.005), rng.uniform(500, 1900), 0.55)
        add(total, fade(grain, 0.0008, 0.006) * rng.uniform(0.08, 0.5), seconds(at))
    return fade(total, 0.01, 0.06)


def dough(rng) -> np.ndarray:
    """Two hands land on the dough, press it flat on a wooden table, and it gives way."""
    table = _struck(rng, [92, 151, 263], [1, 0.6, 0.25], [48, 55, 70], 0.25)
    palm = fade(burst(rng, 0.09, 0.013, 520, 0.9), 0.002, 0.03)
    press = _hiss(rng, 0.5, 640, 0.8, 0.22, 0.07)
    total = join(0.75 * table, 0.6 * palm, _later(0.26 * press, 0.2))
    # Small bubbles of air break in it.
    for _ in range(int(rng.integers(2, 5))):
        add(total, 0.14 * _bubble(rng, rng.uniform(330, 620), 3), seconds(rng.uniform(0.28, 0.5)))
    return fade(total, 0.002, 0.06)


def rope(rng) -> np.ndarray:
    """One pull at the rope of a well: hemp in the hands, and the wooden wheel answers."""
    length = 0.8
    count = seconds(length)
    total = 0.32 * np.pad(_hiss(rng, 0.7, 950, 0.8, 0.3, 0.11), (0, count - seconds(0.7)))
    at, end = 0.06, rng.uniform(0.5, 0.62)
    pitch = rng.uniform(0.9, 1.1)
    while at < end:
        # Dry wood turns in small slips. They come faster in the middle of the pull.
        slip = _struck(rng, np.array([310, 545, 905]) * pitch, [1, 0.6, 0.25], [75, 90, 120], 0.09)
        add(total, fade(slip, 0.002, 0.01) * rng.uniform(0.1, 0.3) * np.sin(np.pi * at / end), seconds(at))
        at += rng.uniform(0.022, 0.05) * (1.5 - np.sin(np.pi * at / end))
    return fade(total, 0.01, 0.08)


def bucket(rng) -> np.ndarray:
    """A wooden bucket meets the water deep in the well, tips over and fills."""
    wood = _struck(rng, [178, 296, 471], [1, 0.7, 0.4], [26, 33, 45], 0.35)
    count = seconds(1.3)
    time = np.arange(count) / RATE
    push = shape_spectrum(rng.normal(0, 1, count), lambda f: bell(f, 420, 1.0) * low_pass(f, 2500))
    push = push / np.max(np.abs(push)) * np.exp(-time / 0.16) * np.minimum(time / 0.012, 1)
    total = 0.7 * push
    add(total, 0.45 * wood, 0)
    for _ in range(18):
        freq = rng.uniform(210, 640)
        add(total, _bubble(rng, freq, 1.5) * rng.uniform(0.08, 0.32), seconds(0.12 + abs(rng.normal(0.2, 0.25))))
    # The wall of the shaft gives the splash back.
    echo = np.concatenate([np.zeros(seconds(0.048)), total])[:count]
    return fade(total + 0.45 * shape_spectrum(echo, lambda f: low_pass(f, 900)), 0.002, 0.2)


def jar_fills(rng) -> np.ndarray:
    """Water runs into a clay jar. The air in the jar gets shorter, so its note goes up."""
    length = 1.7
    count = seconds(length)
    time = np.arange(count) / RATE
    low = rng.uniform(210, 250)
    note = low * (1 + 1.5 * (time / length) ** 1.6)
    flow = shape_spectrum(rng.normal(0, 1, count), lambda f: bell(f, 1100, 1.0) * low_pass(f, 4500))
    flow = flow / np.max(np.abs(flow)) * (0.75 + 0.25 * wander(rng, count, 12))
    total = 0.26 * flow
    ring = np.sin(2 * np.pi * np.cumsum(note) / RATE) * (0.6 + 0.4 * wander(rng, count, 22))
    total = total + 0.16 * ring
    for _ in range(46):
        at = rng.uniform(0.02, length - 0.25)
        freq = np.interp(at, time, note) * rng.uniform(1.4, 3.2)
        add(total, _bubble(rng, freq, 1.2) * rng.uniform(0.05, 0.26), seconds(at))
    return fade(total, 0.09, 0.35)


def millstone(rng, length: float = 16) -> np.ndarray:
    """A heavy stone goes round on another one: a low roll, grit between them, and the beam that complains."""
    count = seconds(length)
    turns = 4
    angle = 2 * np.pi * turns * np.arange(count) / count
    weight = 0.72 + 0.28 * np.sin(angle + rng.uniform(0, 6.3))
    roll = loop_noise(rng, count, lambda f: bell(f, 105, 0.75) * high_pass(f, 45))
    body = loop_noise(rng, count, lambda f: bell(f, 330, 0.7))
    grit = loop_noise(rng, count, lambda f: bell(f, 1500, 0.8) * low_pass(f, 4000))
    grain = np.abs(loop_noise(rng, count, lambda f: low_pass(f, 24, 3)))
    total = 0.7 * roll * weight + 0.42 * body * weight**1.5 + 0.17 * grit * (0.35 + 0.65 * grain) * weight
    for turn in range(turns * 2):
        # The beam and its peg creak at the same two places of each turn.
        start = (turn + 0.3 + rng.uniform(-0.06, 0.06)) * length / turns / 2
        for step in range(int(rng.integers(5, 9))):
            slip = fade(_struck(rng, [225, 390, 640], [1, 0.6, 0.3], [40, 50, 65], 0.15), 0.002, 0.02)
            place = (seconds(start + step * rng.uniform(0.04, 0.06)) + np.arange(len(slip))) % count
            np.add.at(total, place, slip * rng.uniform(0.15, 0.4))
    return total


def log_down(rng) -> np.ndarray:
    """A log lands on other logs, rolls a little and lies still."""
    first = _struck(rng, [104, 187, 301, 466, 702], [0.8, 1, 0.8, 0.45, 0.2], [20, 24, 31, 42, 60], 0.5)
    total = join(first, 0.45 * burst(rng, 0.08, 0.009, 700, 0.9), np.zeros(seconds(0.7)))
    for at, loud in ((rng.uniform(0.11, 0.15), 0.42), (rng.uniform(0.21, 0.27), 0.2)):
        add(total, loud * fade(_struck(rng, [128, 221, 356, 540], [0.8, 1, 0.6, 0.3], [28, 34, 44, 58], 0.35), 0.003, 0.03), seconds(at))
    add(total, 0.10 * _crumbs(rng, 9, 0.25, 700, 2200), seconds(0.02))
    return fade(total, 0.002, 0.08)


def stone_down(rng) -> np.ndarray:
    """A block of stone lands on the ground: a dull weight, a short knock and a little grit."""
    ground = _struck(rng, [58, 88, 139], [1, 0.8, 0.4], [30, 36, 46], 0.4)
    rock = _struck(rng, [388, 742, 1260], [1, 0.6, 0.3], [70, 85, 110], 0.2)
    total = join(ground, 0.42 * rock, 0.5 * burst(rng, 0.1, 0.012, 480, 1.0), np.zeros(seconds(0.55)))
    add(total, 0.18 * _crumbs(rng, 12, 0.3, 700, 2600), seconds(0.03))
    return fade(total, 0.0015, 0.08)


def sack_down(rng) -> np.ndarray:
    """A full sack falls: a soft weight, cloth, and the grain inside that settles."""
    weight = _struck(rng, [66, 101, 158], [1, 0.7, 0.35], [38, 44, 56], 0.3)
    cloth = _hiss(rng, 0.3, 780, 1.0, 0.012, 0.05)
    grain = _hiss(rng, 0.5, 2100, 0.7, 0.06, 0.09)
    return fade(join(weight, 0.55 * cloth, _later(0.10 * grain, 0.03)), 0.004, 0.08)


def jar_down(rng) -> np.ndarray:
    """A clay jar with water stands down: the hollow belly of the jar, its foot, and the water that moves."""
    belly = _struck(rng, [236, 512, 871, 1390], [1, 0.55, 0.3, 0.12], [24, 34, 46, 64], 0.4)
    foot = burst(rng, 0.05, 0.006, 900, 0.9)
    total = join(0.8 * belly, 0.4 * foot, np.zeros(seconds(0.6)))
    for _ in range(4):
        add(total, 0.16 * _bubble(rng, rng.uniform(300, 520), 1.5) * rng.uniform(0.4, 1), seconds(rng.uniform(0.09, 0.34)))
    return fade(total, 0.002, 0.08)


def basket_down(rng) -> np.ndarray:
    """A basket of willow: a light thing with many dry, small voices."""
    total = join(0.5 * _struck(rng, [148, 262, 430], [1, 0.7, 0.4], [55, 65, 80], 0.2), np.zeros(seconds(0.42)))
    for _ in range(22):
        twig = _struck(rng, rng.uniform(500, 1900) * np.array([1, 1.62]), [1, 0.4], [130, 160], 0.05)
        add(total, fade(twig, 0.0008, 0.01) * rng.uniform(0.04, 0.2), seconds(abs(rng.normal(0.02, 0.09))))
    return fade(join(total, 0.18 * _hiss(rng, 0.3, 1400, 0.9, 0.02, 0.05)), 0.002, 0.06)


def tool(rng) -> np.ndarray:
    """A tool leaves its place at the wall, or comes back to it: the handle on wood, and a short word of the iron."""
    handle = _struck(rng, [282, 467, 760, 1180], [1, 0.8, 0.45, 0.2], [48, 56, 70, 90], 0.25)
    iron = _struck(rng, [1480, 2390, 3710], [1, 0.6, 0.25], [22, 28, 40], 0.35)
    total = join(0.7 * handle, 0.15 * iron, np.zeros(seconds(0.45)))
    add(total, 0.3 * fade(_struck(rng, [340, 560, 890], [1, 0.7, 0.4], [60, 70, 85], 0.2), 0.003, 0.03), seconds(rng.uniform(0.09, 0.14)))
    return fade(total, 0.0015, 0.06)


def ripe_grain(rng, length: float = 20) -> np.ndarray:
    """Wind in ripe grain: dry ears that touch, in long and slow waves. It is lighter and drier than leaves."""
    count = seconds(length)
    gust = _tide(rng, count, (1, 2, 3, 5))
    answer = _tide(rng, count, (2, 5, 9, 13))
    ears = loop_noise(rng, count, lambda f: bell(f, 3100, 0.6) * low_pass(f, 6500))
    straw = loop_noise(rng, count, lambda f: bell(f, 1450, 0.6))
    air = loop_noise(rng, count, lambda f: bell(f, 260, 0.8) * high_pass(f, 80))
    touch = np.abs(loop_noise(rng, count, lambda f: low_pass(f, 30, 3)))
    return 0.35 * air * (0.4 + 0.6 * gust) + (0.45 * straw + 0.38 * ears) * (0.3 + 0.7 * touch) * (0.12 + 0.88 * gust * (0.5 + 0.5 * answer))
