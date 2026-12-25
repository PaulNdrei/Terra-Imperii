# Each place keeps a least and a most of each good (#323)

**One rule for all places.** For each place and each good there are two numbers. When a place holds less than its least, somebody brings the good. It takes no more than its most.

| Place | Least | Most | Who sets it |
| --- | --- | --- | --- |
| Site | its cost | its cost | the building |
| Home | half of a day of food, all the winter wood | a day of food, the winter wood | the family |
| Workshop | what it needs: full | four batches | automatic, or the player |
| What a workshop makes | none | its shelf | automatic, or the player |
| Store | its part of the goal of the city | its shelf | automatic, or the player |

- `Shelves` is a component of a building. It exists only when the player fixed a number.
- `Storage.ShelfOf` gives both numbers with their origin. `Limit` is the most. `Wants` asks for the least.
- The goal of the city in `Supply` is the sum of its places.
- An automatic store takes only goods from the ground and from the places that make them. Only a number of the player takes goods from another store, and never below the least that the player fixed there.
- Homes, sites and workshops can always take from a store. So no slider stops a family or a site.

**What the others get**

- #329: the stack of a camp is a most of the camp. The carriers read the same offers.
- #330: a row of a good can have a smaller automatic most.
- #335: "keep N" sets the most of what a workshop makes. "Bring 10 here" sets a least.

**Steps**

- [ ] Rules and orders, with tests
- [ ] Panel, words in both languages, robot game
- [ ] 60 seeds and 1,000 people against `main`
- [ ] Product brief, architecture, pictures
