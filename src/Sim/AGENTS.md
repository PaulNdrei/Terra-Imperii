# The rules of the game

Two computers with the same seed and the same orders must have the same world. LAN play, saves and tests depend on this.

- **Whole numbers only.** Lengths are millimetres, times are ticks (10 in a second). A test refuses `float`, `double` and other sources of difference.
- **Random numbers come only from `world.Random`.** One exception: the land comes from `FixedNoise.Hash`, a SplitMix64 of seed and place with no state.
- **An entity is a number with components.** A component is an immutable record that holds data. A system holds the behavior. Never make a subclass for a new kind of unit or building.
- **A list inside a record breaks the state hash,** because its text is only its type name. Give such a record its own `ToString`.
- **A cache in a system must depend only on components.** A loaded game starts with empty caches and must go on in the same way. `OrderTests` compares both.
- **Never keep a counter of reservations.** `Ledger` reads the errands again in each tick. An errand that goes away frees its goods, whatever the reason.
- **Never limit the number of flow fields.** With more goals than the limit, each walker throws away the field of another one, and a tick takes 100 ms. `Ways` drops a field by its age.
- **A flow field gives an exact cost only for finished cells.** A shortcut that stops earlier makes the way depend on who asked first.
- **Walkers hear of a new road late, on purpose.** `Ways.Beat` gives each goal its own time. A road that counts at once repairs every path in one tick (60 ms for each cell of it).
- **An order can come from another computer.** Give each new order and each new value a check in `OrderCheck`, and a row in `BadOrderTests`.
- **Drop goods with `Reach.Ground`.** A pile in a wall or on a steep cell is lost.
- **The plan, an order and direct control start the same `Act`.** Put a new rule of the body in `ActionRules`, not in `Planner`.
- **Goods appear or go away only in `ActionSystem` and `Construction`.** `TownTests` counts them.
- **Look at a village for some days after a change of the plan.** Passed tests did not show a builder who walked in and out for ever, or a well that waited two days for one stone.
- **The save reads the fields of each record by itself.** A new component or a new good needs no save code. A new field, or another name, needs a step in `Saves/SaveSteps.cs`. Then run the tests, and commit the two new files of the new format. Never write an old file again.
- **Kinds are data.** A civilization, a unit, a building and a good are entries in a table.
- **One folder for each feature.** A feature reads another one only through its public components.
- When you change a rule on purpose, the fixed hash in `WorldTests` can change. Check the reason before you write the new value.
