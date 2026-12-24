"""The colors of the Persian set, as sRGB hex: warm mud, pale plaster, dark cedar and a little blue, green and yellow glaze."""

from kit.palette import rgb

# Walls and floors
MUD = rgb("D6B98C")
MUD_PALE = rgb("DFC69D")
MUD_DARK = rgb("B28E62")
PLASTER = rgb("EADFC6")
GRAY_GREEN = rgb("A9B49A")
GREEN_DARK = rgb("8F9C82")
RED_FLOOR = [rgb(c) for c in ("A9503F", "A24A3A", "B15745")]
ROOF = [rgb(c) for c in ("BFA278", "B4966C", "C9AE84", "AD9069")]
EAVE = rgb("E2CCA4")
CUT = rgb("B8925F")  # the top of a wall, seen when the roof is hidden
BRICKS = [rgb(c) for c in ("CBA877", "C09C6C", "D5B587", "B99466")]
EARTH = [rgb(c) for c in ("B8936A", "AE8860", "C19D74")]
SOIL = [rgb(c) for c in ("8F6A47", "9A7450")]

# Stone
STONE = [rgb(c) for c in ("B5AEA0", "ABA496", "C0B9AB")]
PALE_STONE = [rgb(c) for c in ("CFC8B9", "C7C0B1")]
DARK_STONE = rgb("7E7A72")

# Wood
CEDAR = [rgb(c) for c in ("8A5A3A", "7F5235", "956443")]
DARK_CEDAR = [rgb(c) for c in ("5F3D29", "694530")]
PALE_WOOD = [rgb(c) for c in ("C49C69", "CFA977", "B8905E")]
REED = [rgb(c) for c in ("CDB26F", "BFA25F", "D8C083")]

# The strong colors. `../AGENTS.md` says where they belong.
BLUE = rgb("4F86A0")
GREEN = rgb("7FA077")
YELLOW = rgb("E3BE62")
RED = rgb("B5523F")
CREAM = rgb("EFE3C8")
BRONZE = rgb("B98A3E")
SILVER = rgb("C6C9C8")
GOLD = rgb("E0AE48")

# Goods and plants
CLAY = [rgb(c) for c in ("C98A5E", "BC7C52", "D49A6E")]
PALE_CLAY = [rgb(c) for c in ("DDBE93", "D3B184")]
TABLET = [rgb(c) for c in ("D2AE80", "C39C6C", "DEBF95")]
LINEN = [rgb(c) for c in ("EFE3C8", "E5D6B6", "F5ECD8")]
SACK = [rgb(c) for c in ("CDB083", "C0A173", "D8BE93")]
WOOL = [rgb(c) for c in ("B5523F", "4F86A0", "D9AE55", "7C8F5E", "EFE3C8")]
BREAD = [rgb(c) for c in ("C98F4E", "B97F40", "D8A565")]
GRAIN = [rgb(c) for c in ("DDB658", "D2A94B", "E6C36C")]
GRAPE = [rgb(c) for c in ("6A3B5A", "7B4866")]
WINE = rgb("7A2F3E")
APPLE = [rgb(c) for c in ("C8402F", "D9583A")]
POMEGRANATE = [rgb(c) for c in ("C23B34", "D4523F")]
FIG = [rgb(c) for c in ("6D4260", "7F5470")]
QUINCE = [rgb(c) for c in ("E8BE4A", "DDB03E")]
CYPRESS = [rgb(c) for c in ("4B6F41", "557A48", "42643A")]
LEAF = [rgb(c) for c in ("73974A", "648A40", "86A957")]
MEADOW = [rgb(c) for c in ("9DAF5F", "93A757", "A8B96A")]
PLANE = [rgb(c) for c in ("88A650", "7A9A46", "98B45E")]
BARK = [rgb(c) for c in ("8B6B4C", "7B5D41")]
FLOWER = [rgb(c) for c in ("D9687A", "E9C95F", "EFE3C8")]
HAY = [rgb(c) for c in ("D8B965", "C9A853")]
WATER = [rgb(c) for c in ("4F9FA8", "5AAAB1")]
SOOT = rgb("43332C")
EMBER = rgb("FF9A3C")
