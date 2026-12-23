"""The colors of the Kushite set, as sRGB hex: red earth, white lime with a red foot, straw, and a little cotton blue."""

from kit.palette import rgb  # noqa: F401  the scripts of the buildings use it too

# Walls
MUD = rgb("C08A5E")
MUD_PALE = rgb("CF9E70")
MUD_DARK = rgb("96633F")
LIME = rgb("F2E7CF")
HEMATITE = rgb("A94A38")
OCHRE = rgb("E0AE58")
CUT = rgb("8A5138")  # the top of a wall, seen when the roof is hidden
ROOF = [rgb(c) for c in ("CC9C70", "C4926A", "D3A67A")]
BRICKS = [rgb(c) for c in ("B5623F", "C27049", "A65536", "C97F56")]
MUD_BRICKS = [rgb(c) for c in ("AF7C52", "BC8A5E", "A17048", "C5966B")]
WET_BRICKS = [rgb(c) for c in ("7E5238", "8B5D40", "744A32")]
SILT = rgb("7E5238")

# Ground and stone
EARTH = [rgb(c) for c in ("C98F62", "D19A6C", "C18558")]
FLOOR = [rgb(c) for c in ("B98459", "B27C52", "C28E63")]
SANDSTONE = [rgb(c) for c in ("D2A878", "C99D6D", "DBB486")]
DARK_SANDSTONE = [rgb(c) for c in ("B78659", "AD7C50", "C09064")]
PALE_STONE = [rgb(c) for c in ("E6D2AC", "DDC79E", "EDDCBB")]
BLACK_STONE = [rgb(c) for c in ("5B5352", "665E5B", "514A4A")]
GRANITE = [rgb(c) for c in ("A08C7B", "96826F", "AD9A88")]
SLAG = [rgb(c) for c in ("4A4240", "554B47", "403938", "6A4E44")]

# The paints. `../AGENTS.md` says where they belong.
BLUE = rgb("4F78A8")
DEEP_BLUE = rgb("2F4F7C")
RED = rgb("B5483A")
YELLOW = rgb("E9B94F")
WHITE = rgb("F7EFDC")
BLUE_GLAZE = rgb("6F9FA6")
BLACK = rgb("3A2C28")
GREEN = rgb("6E9560")
GOLD = rgb("EDB43C")
PAINTS = [HEMATITE, WHITE, OCHRE, WHITE, BLUE, WHITE]
SKIN = rgb("74482F")
COATS = [rgb(c) for c in ("8A4B30", "F0E2C8", "4B352B")]  # of the cattle
HORN = rgb("E8D9B8")

# Wood, straw and leaves
ACACIA = [rgb(c) for c in ("7A5233", "87603D", "6C472C")]
WOOD = [rgb(c) for c in ("9A6A42", "A7764C", "8C5E39")]
STICKS = [rgb(c) for c in ("A98256", "B78F61", "9B754C")]
THATCH = [rgb(c) for c in ("D4AE6C", "DDBA7B", "C9A160", "E4C489")]
OLD_THATCH = [rgb(c) for c in ("B8935A", "C39E63", "AB874F")]
ROPE = rgb("7B4F33")
MAT = [rgb(c) for c in ("DDBE80", "D1B071", "E6CB92")]
THORN = [rgb(c) for c in ("8A9A4C", "7B8C44", "98A658")]  # the leaves of an acacia
PALM = [rgb(c) for c in ("7C9A4C", "6D8B42", "8AA658")]
DRY_GRASS = [rgb(c) for c in ("D9B25C", "CDA44F", "E2C070")]
DOM_NUTS = [rgb(c) for c in ("A85A30", "95502C")]

# Goods
CLAY = [rgb(c) for c in ("C06A44", "B55F3B", "CB7950")]
FINE_CLAY = rgb("EBC9A0")  # the thin painted cups of Meroe
BLACK_CLAY = [rgb(c) for c in ("4D3C36", "57453D")]  # pots that women made by hand
COTTON = [rgb(c) for c in ("F1E8D4", "F8F2E4", "E9DDC4")]
BREAD = [rgb(c) for c in ("C98F55", "BA7F47", "D69F66")]
SORGHUM = [rgb(c) for c in ("C9653E", "D67B4A", "BB5836")]  # its grain is red
MILLET = [rgb(c) for c in ("E0BC5E", "D5AE50", "EACA74")]
ORE = [rgb(c) for c in ("8C4436", "9B5040", "7C3A2F")]
CHARCOAL = [rgb(c) for c in ("3D3533", "463D3A", "342D2C")]
LEATHER = rgb("8A5A38")
IRON = rgb("65666A")
WATER = rgb("4A9294")
SOOT = rgb("43332D")
EMBER = rgb("FF9A3C")
EGG = rgb("F6ECD6")
