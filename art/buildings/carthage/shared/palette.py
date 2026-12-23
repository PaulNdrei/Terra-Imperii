"""The colors of the Carthaginian set, as sRGB hex: white lime, sandstone and red floors, with sea blue and purple."""

from kit.palette import rgb

# Walls and floors
LIME = rgb("F3E8D3")
LIME_WARM = rgb("EADCC0")
ROOF = [rgb(c) for c in ("E2D3B6", "DBCAAA", "E8DBC1")]
CUT = rgb("C9A671")  # the top of a wall, seen when the roof is hidden
SANDSTONE = [rgb(c) for c in ("D9B982", "CFAC74", "E2C692", "C9A56C")]
RUBBLE = [rgb(c) for c in ("CDB58B", "BFA47A", "D8C39C", "B89B70")]
RED_FLOOR = [rgb(c) for c in ("B9604A", "B25A45", "C06850")]
CHIP = rgb("F6EBD8")
MUDBRICK = [rgb(c) for c in ("CFA878", "C49B6A", "D8B486")]
EARTH = [rgb(c) for c in ("CDB287", "C5A97D", "D5BC93")]

# Wood
CEDAR = [rgb(c) for c in ("8A5C3E", "80553A", "966748")]
DARK_CEDAR = [rgb(c) for c in ("61402C", "6B4833")]
PALE_WOOD = [rgb(c) for c in ("C39A67", "CDA674", "B78D5B")]
PITCH = rgb("4B3A33")

# The strong colors. `../AGENTS.md` says where they belong.
PURPLE = rgb("7B3F63")
PURPLES = [rgb(c) for c in ("7B3F63", "8E4A72", "6A3357", "A0628A")]
BLUE = rgb("4F7F9B")
RED = rgb("B5503C")
YELLOW = rgb("E3B04B")
BRONZE = rgb("B98A3E")
GOLD = rgb("E2AE45")
GREEN = rgb("5E9C76")

# Goods
CLAY = [rgb(c) for c in ("CB8A60", "D59A70", "BF7C54")]
PALE_CLAY = [rgb(c) for c in ("DDB78C", "D3AA7E", "E4C39B")]
LINEN = [rgb(c) for c in ("F1E6CF", "E8DABC", "F7EEDB")]
BREAD = [rgb(c) for c in ("D39B57", "C58945", "DFAE6C")]
GRAIN = rgb("E2B850")
SHELL_DUST = [rgb(c) for c in ("C9A9A0", "BC9A97", "D2B6A6")]
CARVED = rgb("9C6B4A")
SHELL = [rgb(c) for c in ("EFE2CF", "E3CDBB", "D9B9AC", "F5ECDD")]
FISH = [rgb(c) for c in ("8FA9B3", "A5BAC0", "C98F78")]
IVORY = rgb("F3E9D2")
SILVER = rgb("C2C6C7")
GLASS = [rgb(c) for c in ("3F7FA6", "E3B04B", "5C9C8E", "F1E6CF")]
FRUIT = [rgb(c) for c in ("C9402F", "D95B3A")]
FIG = [rgb(c) for c in ("6B3F5C", "7D4B62")]
OLIVE = [rgb(c) for c in ("8A9A5B", "7B8C50", "98A76A")]
LEAF = [rgb(c) for c in ("6F9440", "5D8238", "85A64C")]
ROPE = rgb("CDB083")
WATER = [rgb(c) for c in ("3F9BA6", "459FA9")]
SOOT = rgb("43332C")
EMBER = rgb("FF9A3C")
