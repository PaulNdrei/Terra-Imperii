# Plan: each people has its own list of buildings (#147)

## Parts

1. `Sim/Civilizations/PeopleKind.cs`: one people: its buildings (each can change its shared row) and the names of its towns. `Peoples/Rome.cs` and `Egypt.cs` hold the data. `Sites.cs` goes away.
2. `Placement.Check` needs the city, and refuses a building that is not in the list: `Refusal.NotOfThisPeople`, with a new save format.
3. `BuildingKinds.Of(type)` without a people goes away, so no price can forget the people.
4. The food chain comes from the recipes: who makes bread, and who makes what bread needs. The mayor, the goals, the achievements and the notices ask it.
5. The menu, goals and achievements leave out what a people lacks. The towns of a neighbor come from its people.
6. A test people with no mill, bakery, temple and brick house, which cooks in the market, lives three years, also as a neighbor.
7. `docs/architecture.md` says how to add a people and a building with data only.

## Gaps and decisions (all by an agent)

- **What does each people need?** A hut, a store, a farm, a wood camp, a well and a road: the first village and the hints use them. A test holds it.
- **An achievement or goal that names a missing building?** The achievement does not exist for them, and its branch is complete without it. A goal gets a general text when only a part is missing.
- **Start goods?** The same for all, without what no recipe and no price of the people uses, such as flour.
- **The test people?** An unused number of the enum, added by the tests only. So no unfinished people comes into the saves or the game.
- **Egyptian towns?** Egyptian names of towns of the New Kingdom, with a source in the handbook.
