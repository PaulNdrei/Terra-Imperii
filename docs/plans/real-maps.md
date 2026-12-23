# Plan: a map from the real Earth (#57)

## The way

1. `art/maps/build.py` reads a recipe, ETOPO 2022 and the ecoregions, and writes `src/Sim/Terrain/Maps/<name>.map`. The program holds the file inside itself, so the player downloads nothing.
2. The file holds one value for each 8 m of the game: the height, and the kind of plants. It also holds the line of the river and the place of the city. All are whole numbers.
3. `RealMap` reads the file. `RealStage` makes the heights between the points with whole numbers, and adds the noise of the game. Then the stages that exist dig the river, find the start and plant the forest.
4. `NewGame.Create(name, systems)` and `--map=latium` open it.

## Gaps and decisions

| Gap                                        | Decision                                                                                         | Origin |
| ------------------------------------------ | ------------------------------------------------------------------------------------------------ | ------ |
| The size of the map                        | Measure 768 and 384 cells, then choose                                                           | issue  |
| The seven hills are 8 m wide at this scale | A lens in the recipe makes the ground around Rome larger. The recipe also adds each hill by hand | agent  |
| A real map leaves the sea on any side      | The distance to the shore comes from the sea itself, not from the west edge                      | agent  |
| The plants                                 | A table from the 14 biomes of RESOLVE to a density and a share of pines                          | agent  |
| The river of the Bay of Naples             | The Sarno, with Pompeii as the place of the city                                                 | agent  |
| Lakes (Bracciano, Albano)                  | Not in this issue: the game has no lakes. Say it in the PR                                       | agent  |
| The credit in the game                     | A page in the start menu, with few lines                                                         | issue  |
| Saves                                      | The save holds the whole land, so it needs no new format                                         | code   |
