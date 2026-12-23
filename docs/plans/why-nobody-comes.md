# The city says why nobody comes (#176)

## Plan

1. `Sim/Families/Growth.cs`: the conditions of a new family and of a birth in one place. The rules and the screen read the same ones.
2. The sign of the people shows the four conditions as small signs. Its tip and the page "People" give each one with its repair.
3. No page says "all is well" while no family can come.
4. A traveller: a real person who walks to the store, says the reason and goes on.
5. The top bar counts what people carry.
6. A site says "on the way" when the city has the goods.

## Decisions of an agent

- The signs are bed, bowl, flame and face. A missing one is amber and full, and a done one is quiet.
- A traveller comes only when a home has two free beds for a season and nobody came. The same city sees the next one two seasons later. Nobody comes in winter, or while a neighbor keeps its doors closed.
- A traveller has no needs and no city. Nobody can hurt or command this person.
- A birth also needs a couple. So the page names four conditions there too: couple, bed, food, mood.
- The traveller is in the state, so the saves get a new format.
