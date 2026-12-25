# Plan: families have pets (#253)

The wish behind it: the player comes near to the lives of single people, and a pet says much about a home.

## Decisions of an agent

- **A pet belongs to a family and not to a building.** The issue proposed the number of the home. But a family moves to a better house, and then its dog would change. The number of a family comes from the oldest couple in it (`Family` keeps also the dead). So the pet stays after a move, a birth and a death. It needs no save and no message, and two computers agree.
- The first family of a city always has a pet, so a player sees one in the first minutes. One in three of the others has one, and half in Egypt.
- A pet is only a picture. `src/Play/Pets` thinks (tests need no screen), and `src/Game/Pets` draws.
- Each people has one row of data: how often, which kinds, and the names. Rome and Egypt can be played today, so they get models: a watch dog and a small house dog, a slender dog and a cat. The other peoples get their row in their handbook, with sources.
- Turkeys wait for the Maya. Free horses wait for the stable (#61, #151, #157): no people has one yet.
- The number of a pet on the screen is the number of its family below zero, so it can never be the number of a thing in the rules. No order can name it.

## Steps

1. [ ] `Pets.Of(world)`: who has which pet, with which name. Tests.
2. [ ] The models and movements in `art/animals`: trot, sit, bark, wag, wash, creep and jump.
3. [ ] The life of a dog and of a cat in `src/Play/Pets`: the goals, the way around things, the door, the jump. Tests.
4. [ ] `Game/Pets`: draws them, and finds the walls and roofs that a cat reaches.
5. [ ] Click, card, name on the card of the home and of the person.
6. [ ] Pet it in direct control: the person bends down, and the animal answers.
7. [ ] Sounds: a bark and a purr or a meow.
8. [ ] Handbooks, `docs/product.md`, `docs/architecture.md`, the web page.
9. [ ] Pictures, a film of a day, `motion`, `check`.
