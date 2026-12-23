# Battle tests for the computer players (#193)

## What we make

- `src/Sim/Cities/Mayor.cs`: one version of the intelligence is one row of numbers. `MayorSystem` reads the row. The row of today is `mayor-1`, and the game plays exactly as before.
- A mayor can lead the first city too, and then it also answers messengers.
- `test/rivals/`: plays whole games on all cores, watches them and prints the table. `bun run rivals` starts it.
- `test/rivals/league.json`: the strength of each version.
- The quick form in `bun run check`, and the skill `improve-rivals`.

## Decisions [A]

- **The first city answers with the best manners that it can pay.** Without answers, no deal is ever made and the table says nothing about relations.
- **A game of one version against itself is played once.** With changed places it is the same game.
- **A league, not a cup:** older versions keep their number, and a new one gets its number from its games against them. `mayor-1` has 1000.
- **The time of the decisions stands below the table,** because a clock never says the same thing two times.
- **The rules of the game as they are.** The knowledge is off in the game, so it is off here until `KnowledgeRules.IsOn` changes.
