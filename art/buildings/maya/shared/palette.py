"""The colors of the Maya set, as sRGB hex, from part 2 of `docs/civilizations/maya.md`: white and red plaster, straw, and a little jade."""

from kit.palette import rgb

# Plaster and paint
LIME = [rgb(c) for c in ("EFE6D0", "EBE0C7", "F2EAD7")]
FLOOR = [rgb(c) for c in ("E3D7BC", "DDD0B3", "E8DDC4")]
RED = [rgb(c) for c in ("B5483A", "AD4336", "BD5142")]
DARK_RED = rgb("8F382F")
RED_FLOOR = [rgb(c) for c in ("BE6552", "B85E4C")]
DAUB = [rgb(c) for c in ("C99E70", "C4986A", "D0A679")]
DAUB_DARK = rgb("A97E54")  # the wet foot of a wall
CUT = rgb("8A5E3C")  # the top of a wall, seen when the roof is hidden
CREAM = rgb("F3EBDA")
BLACK = rgb("3A322E")
JADE = rgb("5FA083")
PALE_JADE = rgb("8FC0A4")
OCHRE = rgb("DDA74C")

# Stone
LIMESTONE = [rgb(c) for c in ("D6C9AC", "CDBF9F", "DED2B8", "C6B795")]
DARK_STONE = [rgb(c) for c in ("9C8F78", "8E826C", "A89B83")]
BURNED = [rgb(c) for c in ("F4EFE4", "ECE5D8", "F8F3E8")]  # lime when it leaves the fire

# Straw of palm leaves. The old one at the edge is darker.
THATCH = [rgb(c) for c in ("CDB077", "C6A86D", "D4B983", "BFA067")]
OLD_THATCH = [rgb(c) for c in ("AC9160", "A68A59", "B59A68")]
UNDER = [rgb(c) for c in ("8F7348", "866B42", "987B4F")]
STRAW = [rgb(c) for c in ("DCC187", "D4B77B", "E3CB95")]

# Wood
WOOD = [rgb(c) for c in ("8A5E3C", "946845", "7E5535")]
PALE_WOOD = [rgb(c) for c in ("B98D5C", "C39A69", "AE8251")]
BARK = [rgb(c) for c in ("7A6248", "86704F", "6E5740")]
CUT_WOOD = [rgb(c) for c in ("D9B27C", "CFA56D")]
ROPE = rgb("B99B66")

# Ground and plants
EARTH = [rgb(c) for c in ("B7936A", "BF9C73", "AF8A61")]
DARK_EARTH = [rgb(c) for c in ("7F6146", "886A4D")]
GRASS = [(0.53, 0.64, 0.33), (0.49, 0.61, 0.31), (0.57, 0.66, 0.35)]
LEAF = [rgb(c) for c in ("5C8A42", "4E7A3B", "6B984B", "457036")]
PALM = [rgb(c) for c in ("6F9B47", "5F8B3F", "7FA952")]
MAIZE_LEAF = [rgb(c) for c in ("7FA24A", "8DAF55", "6F9341")]
LILY = rgb("F5EFE6")
WATER = rgb("4F9189")

# Food
MAIZE = [rgb(c) for c in ("E8BE55", "F0D9A0", "D9A441", "A6493A")]  # the ears have four colors
HUSK = [rgb(c) for c in ("DCCB92", "CDBB80")]
BEANS = rgb("3F302C")
SQUASH = [rgb(c) for c in ("D98A3D", "C9A24B", "8FA052")]
AVOCADO = [rgb(c) for c in ("4F6B38", "42592F")]
CHILI = rgb("C23A2C")
CACAO = [rgb(c) for c in ("7A4630", "6A3B28")]
DOUGH = rgb("EFE0B8")
CHOCOLATE = rgb("6B3E2B")

# Goods
CLAY = [rgb(c) for c in ("C5794F", "B96C45", "CF8860")]
ORANGE_CLAY = [rgb(c) for c in ("D98B4E", "D07F44")]
BASKET = [rgb(c) for c in ("C8A668", "B99758", "D3B47A")]
OBSIDIAN = rgb("2F3436")
CHERT = [rgb(c) for c in ("8C7B68", "7D6D5C")]
SPOTS = rgb("5A3B26")
JAGUAR = rgb("DDA453")
COTTON = [rgb(c) for c in ("EFE3C8", "F4ECDA")]
BLUE_GREEN = rgb("5E9A93")
CLOTH = [rgb("B5483A"), rgb("5E9A93"), rgb("EFE3C8"), rgb("DDA74C")]
FEATHERS = [rgb(c) for c in ("3F8F6B", "4FA37D", "B5483A")]
CHARCOAL = [rgb(c) for c in ("3F3734", "4A413D", "35302E")]
ASH = [rgb(c) for c in ("A79E93", "B5ACA0")]
EMBER = rgb("FF9A3C")
FLAME = rgb("F7C04A")
SKIN = [rgb(c) for c in ("8D5A3B", "9E6845", "AF7850", "BD885F")]
