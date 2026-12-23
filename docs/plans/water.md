# Plan: fields need water (issue 92)

## The decisions of the agent

- **Climate.** A component of the land: the rain of each season in percent of what grain needs, and how often a dry year comes. The numbers are a table by map. A numbered map and Latium have enough. Athens and Carthage are half dry. Alexandria is dry. A save with no climate is a wet land.
- **Dry year.** Never in the first two years, and never two in a row. It comes from the seed and the year alone.
- **Water places.** A table with the river and the canal: how each one fills, where it is full and where its effect ends. The next kinds are new rows.
- **A plot** keeps the water of its water places. The growth is still a rule of the clock: fertility, warmth, and the water of each season. A new canal never changes what already grew.
- **A canal** is a kind of building of one cell with no price: only work. The water comes to a cell when the ground is at most 1.8 m over the water. So the order refuses what goes uphill.
- **The player drags a line, and the canal finds the way** along the hill and around houses.
- **To cross it:** a person wades slowly, as at a ford. A road over a canal is a small bridge. A closed canal could cut a city in two, and then people die on long walks.
- **A village in a dry land begins with a canal** from the river to its field, and the mayor of a neighbor digs one for each dry field.

## Steps

1. The rules in `src/Sim/Water`, the growth, the saves and the order.
2. The words, the menu and the draft in `src/Play`, and the bytes in `src/Net`.
3. The picture: the channel, the water, the ground and the help.
4. 20 seeds for three years, before and after.
