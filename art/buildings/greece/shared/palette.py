"""The colors of the Greek set, as sRGB hex: earth and pale stone for the homes, and paint only where the city meets."""

from kit.palette import rgb  # noqa: F401  the scripts of the buildings use it too

# Walls
MUD = rgb("D2AE80")
MUD_PALE = rgb("DDBC90")
MUD_DARK = rgb("BE976A")
PLASTER = rgb("EFE3C8")
RED = rgb("B5523C")
YELLOW = rgb("E3B455")
CUT = rgb("96694A")  # the top of a wall, seen when the roof is hidden
BRICKS = [rgb(c) for c in ("C79F70", "D2AE80", "BC9264", "DAB98C")]

# Roofs: pale clay, less red than in Rome
TILES = [rgb(c) for c in ("C58260", "CB8E6A", "BF7B57", "D09A76", "C4865F", "D5A37F")]
COVERS = [rgb(c) for c in ("AD6A4C", "B57555", "A46044")]
MARBLE_TILES = [rgb(c) for c in ("E7DCC4", "DDD0B5", "EFE6D2", "D8CAAE")]

# Stone and ground
LIMESTONE = [rgb(c) for c in ("D6C6A3", "DFD1B1", "CBB994", "D2C19C")]
MARBLE = [rgb(c) for c in ("EDE3CD", "E6DAC1", "F3EBD9")]
COBBLE = [rgb(c) for c in ("D3C4A2", "C9B994", "DCCEAF", "BFAE8A", "D0BD95")]
EARTH = [rgb(c) for c in ("C6A273", "CFAD7F", "BC9767")]
GRASS = [rgb(c) for c in ("A5AE62", "B1B66C", "98A458", "BDBB77")]
LAVA = [rgb(c) for c in ("6E6A68", "7B7673", "625E5D")]  # the stone of the mills

# The paints of public buildings. `../AGENTS.md` says where they belong.
BLUE = rgb("3F6391")
BAND = rgb("B4483A")
GOLD = rgb("E4B24A")
BLACK = rgb("3B3432")
CREAM = rgb("EFE6D2")

# Wood and plants
WOOD = [rgb(c) for c in ("99683F", "A67548", "8A5B35")]
DARK_WOOD = [rgb(c) for c in ("63422B", "704C31", "583A25")]
PALE_WOOD = [rgb(c) for c in ("C2935A", "CFA268", "B4854E")]
OLIVE = [rgb(c) for c in ("8E9C6B", "9DAA7B", "7E8D5E", "ADB88E")]
LAUREL = [rgb(c) for c in ("5E8443", "6D944E", "507539")]
VINE = [rgb(c) for c in ("7C9C45", "8DAB52", "6C8B3B")]
GRAPE = rgb("6E4468")
BARK = [rgb(c) for c in ("8A7760", "7B6954", "988469")]

# Goods
CLAY = [rgb(c) for c in ("CC7647", "D58452", "BF6A3E")]
JAR = [rgb(c) for c in ("CB8B62", "D59A72", "BF7C54")]  # the coarse clay of storage jars
WET_CLAY = [rgb(c) for c in ("A98768", "9C7B5E", "B49273")]
OIL = rgb("B9A63C")
OLIVES = [rgb(c) for c in ("5B4A56", "7F8C48", "4D3F4B", "6E7B3E")]
WINE = rgb("7B3040")
BREAD = [rgb(c) for c in ("CB8E4A", "BC7D3B", "D9A05A")]
GRAIN = [rgb(c) for c in ("E3B850", "D9AC45", "EBC468")]
FLOUR = rgb("F2E8D2")
FIGS = [rgb(c) for c in ("6B4A66", "7E5876", "8FA050")]
STRAW = [rgb(c) for c in ("DDB75F", "CFA44E", "E8C878")]
PURPLE = rgb("7B4A6B")
GREEN = rgb("8C9A4F")
GRAY = rgb("8E8A82")
WOOL = [rgb(c) for c in ("EDE2CB", "E3D5B9", "F4ECDA")]
BRONZE = rgb("B98A3E")
WATER = rgb("4F9FAA")
SOOT = rgb("42332D")
EMBER = rgb("FF9A3C")
FLAME = rgb("F6C24B")
SKIN = [rgb(c) for c in ("E2B48C", "CF9B72")]
