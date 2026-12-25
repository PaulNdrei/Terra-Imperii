# A canal that looks dug into the land (#296)

The rules, the price and the saves do not change. Only `src/Play/Water` and `src/Game` change.

## Causes

- The picture puts the water 0.5 m below the ground, so from a normal camera the near bank hides it. The banks are steep.
- `ChannelShape` joins the middles of the borders of the cells, so each turn is a knee.
- `Clear` makes worn, pale earth along the canal, as beside a house. So the wet ground looks like sand.
- The first and the last cell have the same width and depth as all others.

## Decisions, by an agent

1. **Bends:** a new class smooths the line over some cells and adds small waves. It stays 0.4 m near the old line, and nearly on it beside a building or a bridge. The planned cells count too, so a ready part does not move while people dig the next one.
2. **Water:** 0.24 m below the ground. It climbs at most 7 cm for each cell, only in the picture.
3. **Mouth:** the canal gets wider towards the river, and its bank goes down there.
4. **End:** the canal gets narrow and shallow. Beside a field, three thin furrows with water go on between the rows.
5. **Banks:** low, uneven, with the colors of the ground around them. Reeds, high grass and small stones stand in groups, only where the canal has water, and never beside a road.
6. **Digging:** a new cell sinks from flat earth. The water comes from the river, cell by cell.
7. **Hole in the ground:** the shader reads one small picture of the distance to the canal, and has no second copy of the lines.

## Steps

- [ ] The line, the width and the ends in `src/Play/Water`, with tests
- [ ] The picture of the hole, the mesh and the shaders
- [ ] The plants and the stones
- [ ] The furrows in the field
- [ ] Pictures in Egypt and Latium, in summer and in winter, `play-test canal`, motion
