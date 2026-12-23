"""Reads the height of the ground and the ecoregions of a part of the Earth."""

import struct
import zipfile
import zlib
from pathlib import Path
from typing import NamedTuple

import numpy as np

import sources

# ETOPO 2022 has one value for each 15 arc seconds.
PER_DEGREE = 240
TILE = 15


class Window(NamedTuple):
    """Whole points of ETOPO. Columns go east from 180 W, and rows go south from 90 N."""

    west: int
    north: int
    columns: int
    rows: int

    def place(self, lon, lat):
        """The column and the row of a place, with a fraction. The value of ETOPO is for the middle of its square."""
        return (lon + 180) * PER_DEGREE - 0.5 - self.west, (90 - lat) * PER_DEGREE - 0.5 - self.north

    def lon(self, column):
        return (self.west + column + 0.5) / PER_DEGREE - 180

    def lat(self, row):
        return 90 - (self.north + row + 0.5) / PER_DEGREE


def window(west: float, east: float, south: float, north: float, margin: int) -> Window:
    left, right = (int((lon + 180) * PER_DEGREE) for lon in (west, east))
    top, bottom = (int((90 - lat) * PER_DEGREE) for lat in (north, south))
    return Window(left - margin, top - margin, right - left + 1 + 2 * margin, bottom - top + 1 + 2 * margin)


def read_tiff(file: Path) -> np.ndarray:
    """A picture of ETOPO: 32-bit fractions in squares, packed with deflate and the predictor for fractions."""
    data = file.read_bytes()
    if data[:4] != b"II*\0":
        raise ValueError(f"{file.name} is not a simple TIFF.")
    start = struct.unpack_from("<I", data, 4)[0]
    tags = {}
    for i in range(struct.unpack_from("<H", data, start)[0]):
        tag, kind, count, value = struct.unpack_from("<HHII", data, start + 2 + 12 * i)
        if kind == 3 and count == 1:
            value &= 0xFFFF
        tags[tag] = struct.unpack_from(f"<{count}I", data, value) if kind == 4 and count > 1 else (value,)
    (wide,), (high,), (side,) = tags[256], tags[257], tags[322]
    if (tags[258][0], tags[259][0], tags[317][0], tags[323][0], tags[339][0]) != (32, 8, 3, side, 3):
        raise ValueError(f"{file.name} is packed in another way.")
    across = -(-wide // side)
    whole = np.zeros((-(-high // side) * side, across * side), dtype="<f4")
    for i, (offset, length) in enumerate(zip(tags[324], tags[325], strict=True)):
        raw = np.frombuffer(zlib.decompress(data[offset:offset + length]), dtype=np.uint8).reshape(side, side * 4)
        # Each byte is the difference to the one before it. The four bytes of a number lie in four planes, high one first.
        planes = np.cumsum(raw, axis=1, dtype=np.uint8).reshape(side, 4, side)
        values = np.ascontiguousarray(planes[:, ::-1].transpose(0, 2, 1)).view("<f4")[..., 0]
        row, column = i // across * side, i % across * side
        whole[row:row + side, column:column + side] = values
    return whole[:high, :wide]


def heights(area: Window) -> np.ndarray:
    """The height in metres of each point of the window."""
    result = np.zeros((area.rows, area.columns))
    size = TILE * PER_DEGREE
    for tile_row in range(area.north // size, (area.north + area.rows - 1) // size + 1):
        for tile_column in range(area.west // size, (area.west + area.columns - 1) // size + 1):
            name = sources.tile_name(90 - tile_row * TILE, tile_column * TILE - 180)
            tile = read_tiff(sources.fetch(sources.ETOPO + name))
            top, left = tile_row * size - area.north, tile_column * size - area.west
            rows = slice(max(top, 0), min(top + size, area.rows))
            columns = slice(max(left, 0), min(left + size, area.columns))
            result[rows, columns] = tile[rows.start - top:rows.stop - top, columns.start - left:columns.stop - left]
    return result


def read_biomes(table: bytes) -> list[int]:
    """The number of the biome of each record, from the table (.dbf) of the ecoregions."""
    count, start, size = struct.unpack_from("<IHH", table, 4)
    place = 1
    for at in range(32, start - 1, 32):
        name = table[at:at + 11].split(b"\0")[0].decode("ascii")
        if name == "BIOME_NUM":
            break
        place += table[at + 16]
    else:
        raise ValueError("The table has no BIOME_NUM.")
    wide = table[at + 16]
    return [int(float(table[start + i * size + place:start + i * size + place + wide].strip() or b"0")) for i in range(count)]


def fill(shape: list[np.ndarray], area: Window) -> np.ndarray:
    """The points of the window inside the rings of one shape. A ring inside another one is a hole."""
    inside = np.zeros((area.rows, area.columns), dtype=bool)
    for ring in shape:
        columns, rows = area.place(ring[:, 0], ring[:, 1])
        for x, z, next_x, next_z in zip(columns[:-1], rows[:-1], columns[1:], rows[1:], strict=True):
            low, high = min(z, next_z), max(z, next_z)
            for row in range(max(0, int(np.ceil(low))), min(area.rows, int(np.ceil(high)))):
                cross = x + (row - z) * (next_x - x) / (next_z - z)
                inside[row, max(0, int(np.ceil(cross))):] ^= True
    return inside


def biomes(area: Window) -> np.ndarray:
    """The biome of each point of the window. A point in the sea takes the biome of the nearest land."""
    result = np.zeros((area.rows, area.columns), dtype=np.uint8)
    west, east = area.lon(0), area.lon(area.columns - 1)
    north, south = area.lat(0), area.lat(area.rows - 1)
    with zipfile.ZipFile(sources.fetch(sources.ECOREGIONS)) as pack:
        numbers = read_biomes(pack.read("Ecoregions2017.dbf"))
        with pack.open("Ecoregions2017.shp") as shapes:
            shapes.read(100)
            for number in numbers:
                size = 2 * struct.unpack(">ii", shapes.read(8))[1]
                record = shapes.read(size)
                if size < 44:
                    continue
                left, bottom, right, top = struct.unpack_from("<4d", record, 4)
                if left > east or right < west or bottom > north or top < south:
                    continue
                parts, count = struct.unpack_from("<2i", record, 36)
                starts = [*struct.unpack_from(f"<{parts}i", record, 44), count]
                points = np.frombuffer(record, "<f8", 2 * count, 44 + 4 * parts).reshape(-1, 2)
                rings = [points[a:b] for a, b in zip(starts, starts[1:])]
                near = [ring for ring in rings if ring[:, 0].min() <= east and ring[:, 1].max() >= south
                        and ring[:, 1].min() <= north]
                result[fill(near, area)] = number
    return spread(result)


def spread(values: np.ndarray) -> np.ndarray:
    """Gives each empty point (0) the value of a point beside it, again and again."""
    values = values.copy()
    if not values.any():
        raise ValueError("No ecoregion covers this place.")
    while not values.all():
        for axis, step in ((0, 1), (0, -1), (1, 1), (1, -1)):
            beside = np.roll(values, step, axis)
            edge = [slice(None), slice(None)]
            edge[axis] = 0 if step == 1 else -1
            beside[tuple(edge)] = 0
            values = np.where(values == 0, beside, values)
    return values
