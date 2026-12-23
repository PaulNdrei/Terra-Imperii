# Plan: a good is one row (#150)

**Wish of the person:** each people has its own food and cloth, on one shared architecture with few exceptions.

## Gaps and decisions (all by an agent)

1. **Which crop does a field grow?** The row of the crop names its peoples. A crop with no name is for all others. `BuildingKind.Gathers` follows from it, so a field needs no new state and the hash stays.
2. **What does a home keep?** One of four: nothing, a meal for each day, a simple food in worse times, or fuel for the winter. This is what bread, grain and wood do today.
3. **Which food first?** The one with the better mood. Bread and grain keep their order.
4. **How can a test add a food as a row?** The test project compiles the rules again, with one more name and one more row in `Good.cs`. So the game needs no door for tests, and a forgotten place fails.
5. **Skills:** an array by name. The hash text of a person stays the same. Format 8 of the saves.
6. **The look:** one table in `Game/Goods` with the form, the size, the load of the hands and the picture. A people can have its own row. A test finds a good with no row. The first use: flat bread in Egypt.

## Steps

1. The columns and their readers. 2. The skills. 3. The look. 4. The docs.
