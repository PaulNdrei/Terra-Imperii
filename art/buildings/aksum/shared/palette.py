"""The colors of the Aksumite set, as sRGB hex: layers of gray and brown stone, dark beams, earth, and a little ivory and gold."""

from kit.palette import rgb

# Walls. Each stone of a wall takes one of the tones.
SANDSTONE = [rgb(c) for c in ("C2A27C", "B8966F", "CBAE8A", "A48663", "BFA385", "A79C8A")]
GRAY = [rgb(c) for c in ("9EA3A0", "92978F", "ABAFAA", "8A8F8B")]
PALE_GRAY = [rgb(c) for c in ("BCC0B9", "B2B6AE", "C6C8C0")]
RUBBLE = [rgb(c) for c in ("A8977F", "9A8C78", "B5A48A", "8F857A", "BCA88A")]
CORNER = [rgb(c) for c in ("D2BA98", "C9B08C", "D9C4A5")]
MUD = rgb("B78F66")
MUD_PALE = rgb("C9A57C")
MUD_DARK = rgb("96714F")
LIME = rgb("EADFC9")
CUT = rgb("9C8468")  # the top of a wall, seen when the roof is hidden
SLATE = [rgb(c) for c in ("7F8482", "8A8F8C", "757A7B")]  # the flat stones on the edge of a roof
ROOF = [rgb(c) for c in ("A88A63", "B1946D", "9E815B", "AA9068")]

# Ground
EARTH = [rgb(c) for c in ("A98660", "B38F68", "9F7D58")]
SOIL = [rgb(c) for c in ("80604A", "8B6950")]
FLOOR = [rgb(c) for c in ("B4936C", "AC8B65")]
FLAG = [rgb(c) for c in ("B3AFA3", "A8A69C", "BDB8AB")]

# Wood and straw
BEAM = [rgb(c) for c in ("7A5236", "6F4A30", "855B3E")]
BEAM_END = [rgb(c) for c in ("A97C52", "B58759", "9F744C")]  # the cut end is paler than the side
WOOD = [rgb(c) for c in ("9A6D45", "8E633E", "A6784E")]
PALE_WOOD = [rgb(c) for c in ("C39A66", "CDA673", "B88F5B")]
STICKS = [rgb(c) for c in ("8C6B49", "7D5F41")]
THATCH = [rgb(c) for c in ("CDB37C", "C2A66E", "D8C08B", "BB9E66")]
OLD_THATCH = [rgb(c) for c in ("A48A5B", "967D51", "8A7349")]
ROPE = rgb("D9C08C")
THORNS = [rgb(c) for c in ("8E7A62", "7E6B56", "9C876C")]
DRY = [rgb(c) for c in ("6E5D47", "63533F", "786650", "6A6146")]  # cut branches with their dry leaves

# Goods
IVORY = [rgb(c) for c in ("EFE2C2", "E8D8B4", "F4EACF")]
IVORY_DARK = rgb("CDB68A")
GOLD = rgb("D9AE4F")
IRON = rgb("5F6266")
CLAY = [rgb(c) for c in ("B4573D", "A84F37", "C0654A")]
BLACK_CLAY = [rgb(c) for c in ("4B3D37", "554640")]
BASKET = [rgb(c) for c in ("D5B06A", "C9A25C")]
SACK = [rgb(c) for c in ("CDB083", "BFA173", "D8BE93")]
BREAD = [rgb(c) for c in ("C9A27A", "BD946B", "D3AF88")]
TEFF = [rgb(c) for c in ("A9713F", "B57E4A")]
GRAIN = [rgb(c) for c in ("DDB658", "CFA74C", "E6C36C")]
LENTILS = rgb("C7663C")
FLOUR = rgb("EADCC0")
COTTON = [rgb(c) for c in ("F1E8D6", "E9DEC8")]
STRAW_CLOTH = rgb("E3CFA6")
RED = rgb("B65A45")
VIOLET = rgb("A77B93")
BLUE = rgb("5F7F96")
WOOL = [RED, COTTON[0], BLUE, STRAW_CLOTH, VIOLET]
HIDE = [rgb(c) for c in ("A97B55", "8A5F41", "C6A078")]
MEAT = rgb("A24E3E")

# Plants and water
JUNIPER = [rgb(c) for c in ("4E6B48", "587552", "456041")]
ACACIA = [rgb(c) for c in ("7F9A4C", "8CA756", "728D45")]
OLIVE = [rgb(c) for c in ("8C9C72", "7F9067", "99A87F")]
GRASS = [rgb(c) for c in ("A9AC5E", "9CA254", "B7B66C")]
TURF = [rgb(c) for c in ("98A65A", "8E9D54", "A3AE62")]
CROP = [rgb(c) for c in ("C2B25A", "A9AE58", "D1BC64")]
BARK = [rgb(c) for c in ("7B604A", "6C543F")]
POOL = [rgb(c) for c in ("6A8F78", "47736A", "315C5A")]  # still water that waits for months
DAMP = [rgb(c) for c in ("7C8274", "72796A", "868B7B")]  # stones that the water leaves dark and green
REED = [rgb(c) for c in ("7F9450", "8FA25A", "6F8548")]
WATER = [rgb(c) for c in ("6FA8A0", "4F8F8E", "3F7B7F")]
SOOT = rgb("3F332D")
EMBER = rgb("FF9A3C")
FLAME = rgb("F2C14E")
