# Goods as signs (#318)

**Why:** the player reads a cost, a stock and a recipe from pictures with numbers, at once and in any language.

## The parts

- `src/Play/Goods/GoodLine.cs`: one line of signs. Each sign has a good, a number and a name. The whole line has the old sentence as its name.
- `src/Play/Goods/GoodLines.cs`: makes the lines of a price, a recipe, a site, a workshop, a store, a home, a cart and a trade.
- `src/Game/Interface/GoodTable.cs`: draws lines of signs. All places use it.

## Decisions of an agent

- A missing good shows "2 of 8" with the warning sign. The city has 2 of the 8.
- A workshop shows needs, makes and keeps, each as "3 of 4". Keeps are the tools and what else lies there. A tip on a sign has the name and the recipe.
- The state of a site in its panel names no goods, because the line below has them. A led person still reads the whole sentence.
- The messenger still speaks in sentences. Below the words are the signs of what each side brings.
- The notices, the goals and the wishes stay sentences. They say what to do.
- The ways to learn a building (`way.School`) belong to the page of the knowledge (#173), and no player can see them yet.

## Steps

- [ ] Test and lines
- [ ] Table, tip, pointer
- [ ] Panels, cart, home, trade, messenger
- [ ] Robot game, pictures in both languages, large letters
