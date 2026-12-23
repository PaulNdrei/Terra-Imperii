# The rules of the game

Two computers with the same seed and the same orders must have the same world. LAN play, saves and tests depend on this.

- **Whole numbers only.** Lengths are millimetres, times are ticks (10 in a second). A test refuses `float`, `double` and other sources of difference.
- **Random numbers come only from `world.Random`.** One exception: the land comes from `FixedNoise.Hash`, a SplitMix64 of seed and place with no state.
- **An entity is a number with components.** A component is an immutable record that holds data. A system holds the behavior. Never make a subclass for a new kind of unit or building.
- **A list inside a record breaks the state hash,** because its text is only its type name. Give such a record its own `ToString`.
- **Kinds are data.** A civilization, a unit, a building and a good are entries in a table.
- **One folder for each feature.** A feature reads another one only through its public components.
- When you change a rule on purpose, the fixed hash in `WorldTests` can change. Check the reason before you write the new value.
