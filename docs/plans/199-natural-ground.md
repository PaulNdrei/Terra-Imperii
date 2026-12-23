# Plan: a ground that looks like a real land (#199)

1. `Play/Maps/LandCharacter.cs`: the colors, the thirst and the stones of each real map. A new land has its own. The cards of the maps use the same colors.
2. `Game/Land/GroundKinds.cs`: for each corner, how green, bare, high (grass) and stony the ground is, and how light. The height, the water, the slope and soft noise decide it. The graphics card reads it as one picture, which takes the place of one noise, so a pixel costs the same.
3. The ground and the short grass share one function of color. In autumn they become only a bit golden.
4. The ground beside a building or a road is worn: earth, then thin grass. It appears softly. No paths: #182 makes them.
5. `Game/Land/PlantGroups.cs`: bushes, stones, flowers and high grass stand in groups, with a large one and smaller ones around it. Between them the ground is empty.
6. Pictures: `main` and three versions, from near, usual, hill, wide and far, in each light.

Gaps, decided by an agent: a save does not keep the name of its map. The seed, the place of the settlers and the stone tell it, so old saves get the look too.
