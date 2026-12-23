# Plan: the rules of knowledge (#60)

**Why:** each building is open from the first minute, so the player has nothing to look forward to. The wish behind the issue: a calm city where something new comes now and then, and where the player knows who made it happen and why.

## Facts that changed since the issue

- #10 is closed: the neighbor and its trade are in `main`.
- #109 brought the model of the school: 4 x 4 cells, 1 teacher and 8 pupils. The page of the knowledge does not exist. So the switch stays off and the menu does not offer the school.

## Parts

1. `src/Sim/Knowledge`: the table, one component for each city, the ways to learn, the gains, the school, the system.
2. Few lines in other files: `Placement`, `ActionSystem`, `ActionRules`, `Storage`, `OwnWork`, `Outcomes`, `NoticeSystem`, `GameRules`.
3. `src/Play/Knowledge`: the texts and the data of the next page.
4. Save format 5, tests, a test program with 10 and 20 seeds, `docs/product.md`.

## Gaps and decisions [A]

| Gap                         | Decision                                                                                                                                                                           |
| --------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Where is the switch?        | `KnowledgeRules.IsOn`. When it is off, the system is not in the list, no component exists, and a city with no component has every building open. So nothing else needs a question. |
| How far is a piece?         | One number for all ways: 1,000,000 parts. A lesson, a tick of work, an exchange and an idea each add parts. So all ways help each other.                                           |
| What is the price?          | A school pays in lessons. Each lesson uses 4 loaves and 1 log. More pupils make a lesson faster and not cheaper.                                                                   |
| What is an idea?            | A person with much practice brings a piece forward by a quarter, now and then.                                                                                                     |
| What does the trade teach?  | Each good exchange brings the next piece that the other city knows and we do not. A trade is never the only way, because an old city has no neighbor.                              |
| What does the school study? | The piece that the player chose (a new order `Study`). Else the one that is nearest.                                                                                               |
| Who holds a piece?          | Up to three people, or the class of the school. Grown children learn it from their parents.                                                                                        |
| When does the city forget?  | One year after the last holder is gone, and only with no school. Half of the way stays. A notice comes when only one holder is left. One line turns it off.                        |
| Does a neighbor forget?     | No. Nobody reads its warnings, and it would lose what it can teach.                                                                                                                |
| What about hungry people?   | A school takes no bread while the food of the city is short.                                                                                                                       |
