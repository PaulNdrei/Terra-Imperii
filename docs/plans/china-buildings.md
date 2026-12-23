# Plan: the first Chinese buildings (#210)

Eight models of Han China (AD 25-220) from our Blender scripts. The game does not show them yet.

1. `art/buildings/china/shared/`: palette, tiles, frame with brackets, walls, goods, plants, building site.
2. Eight scripts: farm-home, courtyard-house, granary, well, steam-kitchen, mountain-shrine, silkworm-house, paper-workshop.
3. Tests: the lists in `models.test.ts` and one line in `model-sets.ts`.
4. Pictures, two rounds of improvement, review, pull request.

## Gaps and decisions (all by an agent)

- **Court house:** 15 x 18 m, not 20 x 26 m. It keeps the hall, the court, the gate, the kitchen at the gate and the watchtower.
- **Roofs:** straight slopes. The handbook forbids curled ones. The ridge has thick ends, and each row of tiles ends in a round tile.
- **Farm home:** a straw roof, as in the handbook. The pigsty stands apart, because "joined" is uncertain.
- **Seats:** the people sit on mats, and the tables are low. The handbook has no chairs.
- **Paper workshop:** a roof of split bamboo, from the color `bamboo` of the handbook. No source gives the roof.
