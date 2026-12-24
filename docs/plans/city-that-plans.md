# A computer city that plans (#194)

## Why

The person wants a good intelligence for the computer players. Today `mayor-1` builds the first thing that is missing, one site at a time. It never looks ahead and never improves a building. A rival must be interesting to live beside, not only strong.

## What stays

- `mayor-1` plays as before. Its table of `bun run rivals mayor-1` must be the same after this change.
- A rival stays a small town of about 70 people (`docs/product.md`). A higher skill gets there sooner and lives better. It is not larger.
- The same orders as a player, no gifts and no secrets.

## Parts

| Part               | Place                   | What it does                                                                                              |
| ------------------ | ----------------------- | --------------------------------------------------------------------------------------------------------- |
| Outlook            | `Sim/Cities/Planning`   | The city now, and what is likely some days ahead: people, food, winter wood, forest                       |
| Wishes             | `Sim/Cities/Planning`   | A table: for each wish its points, for how many people, and what fear makes it louder                     |
| Plan               | `Sim/Cities/Planning`   | A component of the state. The city saves its goods for the wish on top, until something important changes |
| Places             | `Sim/Cities/Planning`   | Homes near a well and in a row, camps near the forest and roads where people walk                         |
| Skill              | a component of the city | Easy, normal, hard, very hard. Each one is a row of `Mayors`                                              |
| Character          | `Sim/Diplomacy`         | The traits that exist also change the points of some wishes                                               |
| Page of a new game | `Play/Setup`            | One choice for the skill, and one behind "More" for the character                                         |

## Gaps and answers

- **Does a higher skill bring more people than 70?** No. `docs/product.md` decided the small town, and the skill `improve-rivals` says not to raise it without a decision. [A]
- **New traits, or the traits that exist?** The six traits that exist. A new axis needs new words and rules of diplomacy, and #186 changes these now. [A]
- **Which skill does a game have with no choice?** Normal. An old save also gets normal. [A]
- **What does the skill change?** How often the city thinks, how far it looks ahead, how many things it forgets, and how many sites it has at once. Never the goods or the wish to attack. [P for the last part]
- **Knowledge is off in the game.** The city asks for a school only when the rules allow one. [A]

## Done and next

- [ ] The table, the outlook and the planner, with tests
- [ ] Places and roads
- [ ] Skill in the rules, the saves and the page of a new game
- [ ] Character
- [ ] Rounds of `improve-rivals`, and the proofs of the issue
