# Plan: several neighbors in one game (#167)

- **Start:** `GameChoices.Neighbors` is a list. `NeighborSite` finds up to five places, and the first one does not change.
- **Rules:** each pair of cities has its relation. `Rhythm` shares the time of the player, and `Replies` answers for a city of the computer.
- **Screen:** a flag (color and form) for each city, in the top bar, on the map, on the houses and on the page of the relation.
- **Page of a new game:** the number of neighbors, and a row for each one.
- **Measure:** 20 lands with five neighbors for three years, the messengers in a year with three, and the time of a tick.

Decisions of an agent:

- One neighbor stays the first choice.
- Families stay away only when half of the neighbors closed their doors.
- Two cities of the computer trade with two carriers at most, so their people have time for home.
