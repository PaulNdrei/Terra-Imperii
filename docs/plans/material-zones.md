# Plan: zones of materials (#260)

Decisions by an agent, unless [P].

1. **A zone** is a `Deposit` entity (good, amount left, whole amount) and two values for each corner of the land: the number of the zone and how rich it is (1 to 100). It grows from its heart along the slope, so it is not a circle.
2. **A material is a row** in `MaterialKinds`: the good, the ground that shows it, where nature puts it, and its sizes. A building digs the good of its recipe when the deed is `Dig`. So a second material needs only a row and a building.
3. **Stone** has one small zone a short walk from the start, and three large ones farther away.
4. **Richness is speed:** 50% + the mean richness of the place.
5. **They run out [P].** Each batch takes one unit. "Endless" takes none. "Scarce" begins with a quarter.
6. **The end:** the panel says how much is left. A notice comes at a fifth, and another one at the end. Both name the nearest other zone.
7. **The neighbor** takes the best place by richness and way. It never opens a quarry in a zone where the player digs without a question first: a messenger asks. When the player begins to dig where the neighbor digs, and the zone is half empty, the neighbor complains with the same talks as for land.
8. **Old saves:** a land with no zones has endless stone with the normal speed. This costs one line, and small test lands use it too.
9. **The setting "Materials":** plenty (first), endless, scarce. Behind "More".
10. **Look:** the zones shine when a quarry is in the hand, brighter where they are rich. The large rocks go away one by one, and the ground turns pale and broken.
