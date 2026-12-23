"""The colors of the Celtic set, as sRGB hex, from part 2 of `docs/civilizations/celts.md`: clay, straw and oak, with bright paint on wood and cloth."""

from kit.palette import rgb

# Walls
DAUB = rgb("D9BE8E")
DAUB_DARK = rgb("B4925F")  # the wet foot of a wall
CREAM = rgb("EFE4CC")
CUT = rgb("6A4A30")  # the oak beam on a wall, seen when the roof is hidden

# Straw. The old straw at the eave is darker and has moss.
THATCH = [rgb(c) for c in ("C4A66A", "C9AC71", "BFA165", "CCB076")]
OLD_THATCH = [rgb(c) for c in ("AA9059", "A48E5A", "B0955E", "A09159")]
UNDER = [rgb(c) for c in ("9A7D4C", "8F7345", "A48654")]
STRAW = [rgb(c) for c in ("DDBE76", "D2B067", "E6CB88")]

# Wood
OAK = [rgb(c) for c in ("7A5636", "84603E", "6E4C2F")]
PALE_OAK = [rgb(c) for c in ("B98B58", "C39765", "AD7F4D")]
WITHY = [rgb(c) for c in ("A67F50", "B48D5C", "967146", "BF9A68")]
BARK = [rgb(c) for c in ("6B5038", "77593F", "5F4732")]

# Paint
RED = rgb("B4533A")
YELLOW = rgb("DDA94A")
BLUE = rgb("5B86A8")
SOOT = rgb("3B302B")

# Ground and stone
GRANITE = [rgb(c) for c in ("C9A595", "BBA190", "CDB5A2", "B09C8D")]
EARTH = [rgb(c) for c in ("A98660", "B18E68", "A07D58")]
DARK_EARTH = [rgb(c) for c in ("7F6146", "886A4D")]
GRASS = [rgb(c) for c in ("84994F", "7C9149", "8EA357")]
CLAY = [rgb(c) for c in ("C48A5E", "B97F55", "CF976B")]

# Cloth. The people wear the same colors.
CLOTH = [rgb(c) for c in ("A8483A", "5C7FA0", "D6B04C", "7C8B4F", "8A6A4A", "E9DDC2")]
MADDER, WOAD, WELD, GREEN, BROWN, WOOL = CLOTH
HIDE = rgb("D8C6A6")  # the light middle of a fur
FUR = [rgb(c) for c in ("8B6B4E", "9A7A5A", "7B5D43")]

# Goods
POT = [rgb(c) for c in ("8A6048", "7A5442", "9B6E50")]
SALT = [rgb(c) for c in ("F4EFE4", "ECE5D8", "FAF6EE")]
IRON = rgb("62636A")
BRONZE = rgb("BF9043")
GOLD = rgb("E3B34A")
GRAIN = [rgb(c) for c in ("DDB354", "D3A748", "E6C067")]
MEAT = [rgb(c) for c in ("A85848", "95493D")]
CHARCOAL = [rgb(c) for c in ("3F3734", "4A413D", "35302E")]
LEATHER = [rgb(c) for c in ("8D5E3C", "7D5134")]
BRINE = rgb("8FB5B4")
WATER = rgb("4C93A0")
EMBER = rgb("FF9A3C")
LEAF = [rgb(c) for c in ("6E8F42", "5F803A", "7E9F4C", "54733A")]
