"""Turns a part of the Earth into the land of a game: the lens, the heights and the river.

Only plus, minus, times, divide and the square root are here. Each computer rounds them in the same way, so the same
recipe always gives the same bytes. A sine or a power can differ.
"""

import heapq
from typing import NamedTuple

import numpy as np

from earth import Window, fill

CELL = 2
# The file has one point for each 4 cells. ETOPO has nothing finer at this scale.
STEP = 4
# The noise and the river of the game need the sea to be clearly below 0.
SEA = -3.0


class Lens(NamedTuple):
    """Makes the ground around a place larger, and pushes the rest out. Outside the radius, nothing changes."""

    x: float
    z: float
    radius: float
    magnify: float

    def _flat(self, share):
        rest = 1 - share * share
        return share * (1 - (1 - 1 / self.magnify) * rest * rest)

    def _scaled(self, x, z, share_of):
        across, down = x - self.x, z - self.z
        distance = np.sqrt(across * across + down * down)
        share = np.minimum(distance / self.radius, 1)
        scale = np.where((share > 0) & (share < 1), share_of(share) / np.where(share > 0, share, 1), 1)
        return self.x + across * scale, self.z + down * scale

    def to_earth(self, x, z):
        """From a place in the game to its place on a map with no lens."""
        return self._scaled(x, z, self._flat)

    def to_game(self, x, z):
        def search(wanted):
            low, high = np.zeros_like(wanted), np.ones_like(wanted)
            for _ in range(40):
                middle = (low + high) / 2
                below = self._flat(middle) < wanted
                low, high = np.where(below, middle, low), np.where(below, high, middle)
            return low

        return self._scaled(np.asarray(x, dtype=float), np.asarray(z, dtype=float), search)


class Frame:
    """Goes between longitude and latitude, and metres of the game from the north-west corner."""

    def __init__(self, recipe: dict):
        self.west, self.north = recipe["west"], recipe["north"]
        self.length = recipe["cells"] * CELL
        self.across = self.length / (recipe["east"] - recipe["west"])
        self.down = self.length / (recipe["north"] - recipe["south"])
        lens = recipe.get("lens")
        self.lens = Lens(*self._flat(*lens["at"]), lens["radius"], lens["magnify"]) if lens else None

    def _flat(self, lon, lat):
        return (lon - self.west) * self.across, (self.north - lat) * self.down

    def game(self, lon, lat):
        x, z = self._flat(lon, lat)
        return self.lens.to_game(x, z) if self.lens else (x, z)

    def earth(self, x, z):
        if self.lens:
            x, z = self.lens.to_earth(x, z)
        return self.west + x / self.across, self.north - z / self.down


def at_points(values: np.ndarray, columns: np.ndarray, rows: np.ndarray) -> np.ndarray:
    """The values between four points each."""
    left = np.clip(np.floor(columns).astype(int), 0, values.shape[1] - 2)
    top = np.clip(np.floor(rows).astype(int), 0, values.shape[0] - 2)
    east, south = columns - left, rows - top
    upper = values[top, left] * (1 - east) + values[top, left + 1] * east
    lower = values[top + 1, left] * (1 - east) + values[top + 1, left + 1] * east
    return upper * (1 - south) + lower * south


def open_sea(height: np.ndarray) -> np.ndarray:
    """The points that are not above 0 and touch deep water. A drained marsh below 0 is land."""
    low = height <= 0
    sea = height < -20
    while True:
        wider = sea.copy()
        wider[1:] |= sea[:-1]
        wider[:-1] |= sea[1:]
        wider[:, 1:] |= sea[:, :-1]
        wider[:, :-1] |= sea[:, 1:]
        wider &= low
        if (wider == sea).all():
            return sea
        sea = wider


def shore(height: np.ndarray, area: Window, recipe: dict) -> np.ndarray:
    """The open sea, with the corrections of the recipe. People have drained lakes since the time of the game."""
    def inside(key: str) -> np.ndarray:
        found = np.zeros(height.shape, dtype=bool)
        for part in recipe.get(key, []):
            found |= fill([np.array([*part["ring"], part["ring"][0]])], area)
        return found

    return (open_sea(height) & ~inside("dry")) | inside("wet")


def stretched(height: np.ndarray, sea: np.ndarray, stretch: list) -> np.ndarray:
    """The height in the game, in metres."""
    real, game = zip(*stretch, strict=True)
    return np.where(sea, SEA, np.interp(np.maximum(height, 0), real, game))


def grid(frame: Frame) -> tuple[np.ndarray, np.ndarray]:
    """The places of the points of the file. There is one more point on each side, for the curve at the edge."""
    line = np.arange(-1, frame.length // (CELL * STEP) + 2) * float(CELL * STEP)
    return np.meshgrid(line, line)


def raise_hills(land: np.ndarray, frame: Frame, hills: list) -> np.ndarray:
    """Adds the hills of the recipe. They are flat on the top, so that a player can build there."""
    x, z = grid(frame)
    for hill in hills:
        at_x, at_z = frame.game(*hill["at"])
        away = np.sqrt((x - at_x) ** 2 + (z - at_z) ** 2) / hill["radius"]
        share = np.clip((1.25 - away) / 0.75, 0, 1)
        land = np.where(land > 0, np.maximum(land, land + hill["height"] * share * share * (3 - 2 * share)), land)
    return land


def low_way(height: np.ndarray, start: tuple[int, int], end: tuple[int, int]) -> list[tuple[int, int]]:
    """The way from point to point (column, row) that stays low. The points of ETOPO in a valley are its lowest."""
    rows, columns = height.shape
    cost = {start: 0}
    before = {}
    queue = [(0, start)]
    while queue:
        spent, at = heapq.heappop(queue)
        if at == end:
            break
        if spent > cost[at]:
            continue
        for down in (-1, 0, 1):
            for across in (-1, 0, 1):
                column, row = at[0] + across, at[1] + down
                if (across, down) == (0, 0) or not (0 <= column < columns and 0 <= row < rows):
                    continue
                climb = max(0, int(height[row, column]))
                total = spent + (14 if across and down else 10) * (20 + climb)
                if total < cost.get((column, row), 1 << 60):
                    cost[column, row] = total
                    before[column, row] = at
                    heapq.heappush(queue, (total, (column, row)))
    way = [end]
    while way[-1] != start:
        way.append(before[way[-1]])
    return way[::-1]


def cut_corners(line: list[tuple[float, float]]) -> list[tuple[float, float]]:
    soft = [line[0]]
    for (x, z), (next_x, next_z) in zip(line, line[1:]):
        soft.append(((3 * x + next_x) / 4, (3 * z + next_z) / 4))
        soft.append(((x + 3 * next_x) / 4, (z + 3 * next_z) / 4))
    return [*soft, line[-1]]


def each_metre(line: list[tuple[float, float]]) -> list[tuple[float, float]]:
    even = [line[0]]
    left = 1.0
    for (x, z), (next_x, next_z) in zip(line, line[1:]):
        length = float(np.sqrt((next_x - x) ** 2 + (next_z - z) ** 2))
        at = left
        while at <= length:
            even.append((x + (next_x - x) * at / length, z + (next_z - z) * at / length))
            at += 1
        left = at - length
    return even


def soften(line: list[tuple[float, float]], reach: int) -> list[tuple[float, float]]:
    """Each place moves to the middle of its neighbors. The ends stay."""
    soft = []
    for i in range(len(line)):
        side = min(reach, i, len(line) - 1 - i)
        across = down = 0.0
        # Not sum(): Python 3.12 changed how it rounds.
        for x, z in line[i - side:i + side + 1]:
            across += x
            down += z
        soft.append((across / (2 * side + 1), down / (2 * side + 1)))
    return soft


def river(height: np.ndarray, area: Window, frame: Frame, course: list) -> list[tuple[float, float]]:
    """The line of the river from its source to the sea, with a place at each metre of the game."""
    stops = [tuple(round(float(value)) for value in area.place(lon, lat)) for lon, lat in course]
    places = [tuple(course[0])]
    for start, end, place in zip(stops, stops[1:], course[1:]):
        # The recipe knows its own places better than the nearest point of ETOPO.
        places += [(area.lon(column), area.lat(row)) for column, row in low_way(height, start, end)[1:-1]]
        places.append(tuple(place))
    line = [tuple(map(float, frame.game(*place))) for place in places]
    for _ in range(3):
        line = cut_corners(line)
    line = soften(each_metre(line), 18)
    # A short piece outside the map keeps the river open at the edge.
    edge = 30
    return [(x, z) for x, z in line if -edge <= x <= frame.length + edge and -edge <= z <= frame.length + edge]
