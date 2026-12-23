"""The colors of the Roman set, as sRGB hex. Every building takes its colors from here."""


def rgb(code):
    return tuple(int(code[i : i + 2], 16) / 255 for i in (0, 2, 4))


# Walls
CREAM = rgb("EBD9B4")
WHITE = rgb("EEE1C6")
OCHRE = rgb("E0B56C")
ROSE = rgb("DDA47E")
DAUB = rgb("CBA070")
RED = rgb("B0503A")
DARK_RED = rgb("8F4133")
CUT = rgb("8A4B34")  # the top of a wall, seen when the roof is hidden

# Roofs
TILES = [rgb(c) for c in ("C96A45", "D67B50", "BC5C3C", "DE8E60", "C5633F", "B15338")]
RIDGE = [rgb(c) for c in ("B85A3A", "C46846", "AA5034")]
THATCH = [rgb(c) for c in ("C9AC72", "D3B97F", "BE9F66", "D9C38E")]

# Stone and brick
STONE = [rgb(c) for c in ("CDBE9F", "D9CBAE", "BDAE91", "C8B694")]
MARBLE = [rgb(c) for c in ("E9DDC4", "E0D3B8", "EFE5D0")]
ROCK = [rgb(c) for c in ("C9B48E", "B8A27D", "D8C49D", "A9946F")]
BRICK = [rgb(c) for c in ("B9633F", "C8754D", "A85436", "D08760")]
MOSAIC = [rgb(c) for c in ("EADBBB", "C9714B", "5C7F80", "3E4B52")]
EARTH = [rgb(c) for c in ("B58C5C", "C09868", "A97F52")]

BLOCK = [rgb(c) for c in ("DCCDAE", "D3C2A0", "E2D5B9")]  # fresh stone from the quarry

# Wood
WOOD = [rgb(c) for c in ("99683F", "A67548", "8A5B35")]
DARK_WOOD = [rgb(c) for c in ("5F3E28", "6B472D", "553622")]
PALE_WOOD = [rgb(c) for c in ("C2935A", "CFA268", "B4854E")]
BARK = [rgb(c) for c in ("6E4B33", "7B563B", "624129")]

# Small things
TEAL = rgb("5E9A93")
BLUE = rgb("6388A3")
YELLOW = rgb("E9B44C")
LINEN = rgb("EFE3C8")
CLAY = [rgb(c) for c in ("C4683F", "B65A36", "D07C50")]
SACK = [rgb(c) for c in ("CDB180", "BFA06E", "D8BF90")]
BREAD = [rgb(c) for c in ("C98A45", "B87637", "D89C55")]
GRAIN = rgb("E2B850")
STRAW = [rgb(c) for c in ("DDB75F", "CFA44E", "E8C878")]
LEAF = [rgb(c) for c in ("6F9440", "5D8238", "85A64C", "4E7434")]
FRUIT = [rgb(c) for c in ("D9482F", "E98C32", "7E3B63", "9DB640")]
BRONZE = rgb("B98A3E")
IRON = rgb("5A5B5E")
EMBER = rgb("FF9A3C")
SOOT = rgb("3B2C27")
WATER = rgb("4FA3A5")
