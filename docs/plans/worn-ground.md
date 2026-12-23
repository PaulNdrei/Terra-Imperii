# The ground remembers the people (#182)

**The wish:** a village looks lived in, and not like models on a carpet. The player sees what the people do, also an hour later.

## Decisions of an agent

- **The wear is in the rules** (`src/Sim/Trails`), so that a saved city and a shared city keep their paths. No rule reads it.
- **A path does not make a walk faster.** Each change of the speed would repair the ways of all walkers (300 ms with 1,000 people). It would also take the worth of a stone road away.
- **Each second,** the system looks at the walkers and adds to their cell. The patches heal in turns.
- **One picture of the whole map** gives the wear to the ground, the grass and the small plants. It goes softly from the old state to the new one.

## Gaps

- How fast the grass wears and heals: play a village for a year and look.
- Why flowers grow in a field: the outline of a plot marks only one of its four corners as cleared.

## Steps

1. The wear, its system, the save format.
2. No plant on a plot, with a test on every map.
3. The picture and the shaders. Look at it at noon, at night, in winter, from near and far.
4. The text of the road, `docs/architecture.md`, `docs/product.md`.
