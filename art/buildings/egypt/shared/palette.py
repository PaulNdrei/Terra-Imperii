"""The colors of the Egyptian set, as sRGB hex: warm mud and white lime, and a few strong mineral paints."""

from kit.palette import rgb  # noqa: F401  the scripts of the buildings use it too

# Walls
MUD = rgb("D9AE78")
MUD_PALE = rgb("E4C08C")
MUD_DARK = rgb("B98655")
LIME = rgb("F1E6CC")
SILT = rgb("8E6545")
CUT = rgb("9C6B45")  # the top of a wall, seen when the roof is hidden
ROOF = [rgb(c) for c in ("DDB887", "D5AE7B", "E3C193")]
BRICKS = [rgb(c) for c in ("B98A5E", "C6976A", "AB7C52", "CFA277")]
WET_BRICKS = [rgb(c) for c in ("8E6545", "9A7050", "82593B")]

# Ground and stone
SAND = [rgb(c) for c in ("DCC08D", "E3C998", "D3B580")]
FLOOR = [rgb(c) for c in ("D0AA7A", "C9A270", "D8B485")]
LIMESTONE = [rgb(c) for c in ("EADCBB", "E2D2AE", "F0E4C8")]
SANDSTONE = [rgb(c) for c in ("DDB983", "D5AE77", "E5C492")]
GRANITE = [rgb(c) for c in ("B9776A", "AD6C60", "C48577")]
DARK_STONE = [rgb(c) for c in ("6B6663", "77716C", "5F5A58")]

# The paints. `../AGENTS.md` says where they belong.
BLUE = rgb("2F7FB0")
DEEP_BLUE = rgb("2A5B8C")
RED = rgb("BF4B30")
GREEN = rgb("4E9B6C")
YELLOW = rgb("EDB73F")
WHITE = rgb("F6EEDB")
BLACK = rgb("3A2C28")
PAINTS = [BLUE, WHITE, RED, WHITE, GREEN, WHITE]

# Wood, reed and leaves
PALM_WOOD = [rgb(c) for c in ("8D6A48", "9A7551", "7F5E3F")]
WOOD = [rgb(c) for c in ("A5713F", "B07C48", "986537")]
REED = [rgb(c) for c in ("D9BC72", "CDAE63", "E3CA86")]
MAT = [rgb(c) for c in ("DCC184", "D0B271", "E6CF98")]
FROND = [rgb(c) for c in ("6C9A3E", "5C8A37", "7DAA4A")]
DRY_FROND = [rgb(c) for c in ("B9A154", "AD9448", "C6AF63")]
PAPYRUS = [rgb(c) for c in ("6FA24B", "7FB057", "619343")]
DATES = [rgb(c) for c in ("B5562B", "C46A34")]
DRIED = [rgb(c) for c in ("7A4530", "8A5236")]  # dates that dried in the sun

# Goods
CLAY = [rgb(c) for c in ("C77F55", "BC7149", "D28D62")]
BLUE_CLAY = rgb("8DB4C2")  # the blue painted pottery of Amarna
LINEN = [rgb(c) for c in ("F3EAD3", "EADFC4", "F8F1DF")]
BREAD = [rgb(c) for c in ("CF9350", "BF8040", "DDA562")]
GRAIN = [rgb(c) for c in ("E6B94E", "DDAE43", "EDC564")]
BEER = rgb("C98B3C")
SCROLL = [rgb(c) for c in ("EDDCA8", "E4D097")]
WATER = rgb("3F9FA8")
SOOT = rgb("4A3830")
EMBER = rgb("FF9A3C")
GOLD = rgb("F0B93A")
