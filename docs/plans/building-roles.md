# Plan for #316: a building names its role

- `Role` is a column of `BuildingKind`. The shared table gives it, and no people can change it. `BuildingKinds.RoleOf(type)` and `Building.Role` read it.
- `Stage` from 1 to 5 is a label in the same row. It only sorts the buildings of one role, the simplest first.
- `Home` (beds and comfort) and `Reach` (temple, market) move into the row. `HomeKinds` goes away.
- `PeopleKind.All(role)` gives the buildings of a role, and `First(role)` the simplest one. `FoodChain` is a list of roles.
- `PlaceFarm` names its building. `ChooseEffort` counts for the whole role.
- `PieceKind.Opens` is a list. `GoodKind.Group` is new.
- The planner of the computer cities wishes for a role, and it takes the best building of it that the city can pay.
- `mayor-1` and `mayor-2` go away.
- The text of a `Building` in the state hash loses its `Kind`. The type, the people and the length already say it, and a list in a row can never break the hash.
- Test: the project in `test/unit/Goods` compiles the rules again with a second farm, a second store and a third home as rows only. A test also refuses `BuildingType.X` in the rules outside of the tables.
- Last: 40 empty goods with 1,000 people (`measure-rules`), and the rivals before and after.
