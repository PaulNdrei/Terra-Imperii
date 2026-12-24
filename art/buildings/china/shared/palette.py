"""The colors of the Chinese set, as sRGB hex, from part 2 of `docs/civilizations/han-china.md`: earth, lime, gray tiles and red posts."""

from kit.palette import rgb

# Walls. Two tones of earth show the layers that people beat hard.
EARTH_WALL = rgb("D2B183")
EARTH_LINE = rgb("C09E70")
EARTH_FOOT = rgb("B08F63")
LIME = rgb("E9DFC8")
CUT = rgb("7A5A40")  # the top of a wall, seen when the roof is hidden

# Roofs
TILES = [rgb(c) for c in ("8F8F88", "979790", "868781", "9F9D94", "90938A")]
PANS = [rgb(c) for c in ("72726D", "7A7973", "6B6B67")]  # the hollow tiles between the round ones
RIDGE = [rgb(c) for c in ("7B7A74", "838179", "73726C")]
DISC = rgb("A9A9A0")
THATCH = [rgb(c) for c in ("C9AC72", "CDB178", "C4A66C", "D1B57E")]
OLD_THATCH = [rgb(c) for c in ("B09564", "B59A69", "A88E5E")]

# Wood and paint
RED = [rgb(c) for c in ("A8473A", "AF4D3E", "A04236")]
WOOD = [rgb(c) for c in ("8F623F", "996B46", "855A39")]
DARK_WOOD = [rgb(c) for c in ("5E4432", "684C38", "553D2D")]
PALE_WOOD = [rgb(c) for c in ("C39C6B", "CDA776", "B99060")]
BAMBOO = [rgb(c) for c in ("B5A45C", "C0AE66", "A99953", "BDB072")]
GREEN_BAMBOO = [rgb(c) for c in ("8E9C55", "98A65E", "83914D")]
INK = rgb("4A4440")
BLUE_GREEN = rgb("5F8583")
YELLOW = rgb("D9AE55")
GREEN = rgb("7C9160")
LACQUER = rgb("8E3329")

# Stone, ground and fire
STONE = [rgb(c) for c in ("BFB39A", "C8BDA5", "B5A98F")]
ROCK = [rgb(c) for c in ("A39C8C", "AEA796", "979081")]
GROUND = [rgb(c) for c in ("B99A6C", "C1A275", "B19164")]
GRASS = [rgb(c) for c in ("94A25A", "8A9A53", "9FAB64")]
SOOT = rgb("3A312D")
EMBER = rgb("FF9A3C")
FLAME = rgb("F6C04E")

# Goods
POT = [rgb(c) for c in ("8D8A82", "99958B", "7F7D77")]  # the gray pots of the Han
GLAZE = [rgb(c) for c in ("6F8A5C", "7B9466")]
BRONZE = rgb("A98A4B")
IRON = rgb("5A5B5E")
HEMP = rgb("D9C9A3")
SACK = [rgb(c) for c in ("C2AC7E", "B8A174", "CBB78B")]
SILK = rgb("F3EAD4")
PAPER = [rgb(c) for c in ("F1E8D2", "EDE2C8", "F5EEDC")]
PULP = rgb("DDD3B8")
WATER = rgb("5E9AA0")
MILLET = [rgb(c) for c in ("DDB454", "E5C06A", "D2A646")]
FLOUR = rgb("F4ECDC")
BUN = [rgb(c) for c in ("F5ECDA", "EFE3CB")]
BASKET = [rgb(c) for c in ("C2A161", "B49355")]
LEAF = [rgb(c) for c in ("6F9048", "7D9E53", "61813F", "86A85C")]
PINE = [rgb(c) for c in ("4F7048", "5A7B50", "466540")]
BARK = [rgb(c) for c in ("7A5D45", "86684D", "6D523C")]
PIG = [rgb(c) for c in ("5B4A44", "665249")]
HEN = [rgb(c) for c in ("B4683C", "E6D6B4", "8C5130")]
CLOTH = [rgb(c) for c in ("D9C9A3", "5F8583", "A8473A", "7C9160", "D9AE55", "A9C0BC")]
