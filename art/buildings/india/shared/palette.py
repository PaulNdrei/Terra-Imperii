"""The colors of the Indian set, as sRGB hex, from part 2 of `docs/civilizations/maurya-india.md`: mud, lime, brick, straw and dark timber."""

from kit.palette import rgb

# Walls
MUD = rgb("D9B98C")
MUD_FOOT = rgb("B98E62")
MUD_ROOM = rgb("E2C9A0")
LIME = rgb("EFE6D2")
LIME_ROOM = rgb("EDE0C6")
BRICK = [rgb(c) for c in ("B9633F", "C06D48", "AE5A39", "C77A53")]
SANDSTONE = [rgb(c) for c in ("DCC39A", "D3B88D", "E3CDA8")]
CUT = rgb("8A6142")  # the top of a wall, seen when the roof is hidden

# Roofs
THATCH = [rgb(c) for c in ("CBB079", "C2A56D", "D3BA86", "BEA06A")]
OLD_THATCH = [rgb(c) for c in ("A98C5A", "B19463", "9F8353")]
TERRACE = [rgb(c) for c in ("DCC8A2", "D5C098", "E2D0AD")]  # beaten lime on a flat roof

# Wood and paint
TIMBER = [rgb(c) for c in ("8A5B35", "93633B", "80532F")]
DARK_TIMBER = [rgb(c) for c in ("5B3B26", "64422B", "523421")]
PALE_TIMBER = [rgb(c) for c in ("BC8E5C", "C69A68", "B28452")]
BAMBOO = [rgb(c) for c in ("C3AC68", "CDB775", "B79F5B")]
RED = [rgb(c) for c in ("B2483A", "BA5142", "A84235")]
BLUE = rgb("4C6A8C")
GOLD = rgb("E3AE4A")
BLACK = rgb("3A3B40")
LOTUS = rgb("D98C86")
STEM = rgb("7C8F5A")

# Ground and fire
GROUND = [rgb(c) for c in ("C49A6A", "CBA374", "BB9162")]
GRASS = [rgb(c) for c in ("93A854", "88A04C", "9FB25E")]
STONE = [rgb(c) for c in ("C2B294", "CDBE9F", "B7A788")]
SOOT = rgb("3B2F2A")
EMBER = rgb("FF9A3C")
FLAME = rgb("F6C04E")

# Goods
CLAY = [rgb(c) for c in ("BE6A45", "C67550", "B3603D")]
IRON = rgb("5A5B5E")
COPPER = rgb("B98A3E")
COTTON = rgb("F1EADB")
WATER = rgb("4F989C")
RICE = rgb("F0E6CB")
GRAIN = rgb("D9B25A")
SALT = rgb("F3EFE6")
OIL = rgb("C99A3A")
JUICE = rgb("C9C27E")
SUGAR = [rgb(c) for c in ("C08A48", "CB9654", "B47E3E")]
HUSK = [rgb(c) for c in ("C9B679", "BFAA6C", "D3C188")]
BASKET = [rgb(c) for c in ("C09A5C", "B58E51")]
SACK = [rgb(c) for c in ("C9AF7F", "BDA271", "D3BB8D")]
SPICE = [rgb(c) for c in ("D8902F", "9C4A2C", "6D7F3F", "E3C25A")]
MANGO = [rgb(c) for c in ("E3A03C", "D98A3A", "B8B04A")]
GARLAND = [rgb(c) for c in ("E8A33B", "F1EADB", "D98C86")]
CLOTH = [rgb(c) for c in ("F1EADB", "B2483A", "4C6A8C", "E3AE4A", "F1EADB", "D98C86")]

# Plants and animals
LEAF = [rgb(c) for c in ("5F8A43", "6C9850", "527A3A", "7AA45A")]
HOLY_LEAF = [rgb(c) for c in ("6E9E4B", "7FAE58", "5F8F42")]
CANE = [rgb(c) for c in ("A9AE57", "B7BA66", "97A04B")]
CANE_LEAF = [rgb(c) for c in ("86A94E", "95B65B", "779A45")]
BARK = [rgb(c) for c in ("8B6E52", "967A5D", "7E6249")]
ZEBU = [rgb(c) for c in ("E3D5BC", "D9C8AB")]
