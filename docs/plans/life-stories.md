# Each life leaves a story (issue 179)

All decisions here are of an agent. The person can change each one.

## The parts

1. `Sim/Lives`: a `Life` on each person, with at most 10 lines. Each line comes from an event of the rules: birth, arrival, work, wedding, child, loss. A line holds the name data of the other person, so it stays true when that person is gone.
2. A line of work counts the days with this work. A day is a season, so 24 days are "six years".
3. "Learned from" is true when a better worker did the same work at the same place, in the first days.
4. The order `Follow` marks a person. The mark is in the world, so a save and a shared city keep it.
5. The news of a marked person and the family come from the lines. They need no new state.
6. A death makes a grave. The family walks there, and the first one lays the stone. Nobody of the family lives: a neighbor from the same city goes. The grave stays, and nobody can build on it.
7. The graves are outside the city, in rows. Each grave keeps the life of the person, and a click shows it.
8. Each people has its form of the grave: a value in `CivilizationKind`, and a model.

## Gaps

- **What of old saves?** People of an old save have no lines, and the panel tells only what happens from now on. No line is ever false.
- **Too many lines?** The least important one goes: short work first, then the oldest loss, then the oldest child.
- **Can the player remove a grave?** No. The place is outside the city, so it seldom disturbs.
