"""What grows in each biome of RESOLVE Ecoregions 2017."""

from typing import NamedTuple


class Plants(NamedTuple):
    """In thousandths: how much of the good ground has forest, and how many of the trees are pines."""

    forest: int
    pines: int


# The number of the biome in the table of the ecoregions. The game has two kinds of trees now.
BIOMES = {
    1: Plants(1000, 0),  # Tropical moist broadleaf forest
    2: Plants(750, 0),  # Tropical dry broadleaf forest
    3: Plants(750, 800),  # Tropical conifer forest
    4: Plants(950, 150),  # Temperate broadleaf and mixed forest
    5: Plants(950, 850),  # Temperate conifer forest
    6: Plants(1000, 900),  # Boreal forest (taiga)
    7: Plants(250, 0),  # Tropical grassland and savanna
    8: Plants(150, 100),  # Temperate grassland and steppe
    9: Plants(250, 0),  # Flooded grassland
    10: Plants(200, 500),  # Mountain grassland
    11: Plants(30, 1000),  # Tundra
    12: Plants(650, 350),  # Mediterranean forest and scrub
    13: Plants(30, 0),  # Desert
    14: Plants(900, 0),  # Mangroves
    98: Plants(0, 0),  # Lake, in older tables
    99: Plants(0, 0),  # Rock and ice
}
