# The civilizations after Rome

The game goes from 2000 BC to AD 1500. These ten have a handbook. Mali, the Aztecs and the Mongols come later and need one first. `docs/product.md` has the rules about the period and about gunpowder.

To make a civilization, use the checklist below. To know its facts, read its handbook.

Read one handbook before you make a building, a person, a name, a piece of music or a rule for that civilization. Each one stands alone, with the same ten parts in the same order.

## How to read a handbook

- **[1]** points to the list of sources at the end. A program opened each source, and a second agent compared the text with it.
- **Uncertain:** marks a point that no source proves. Do not show it to the player as a fact.
- **"Our choice"** or a star marks a thing that an agent chose, such as a size. You can change it. All hex colors are choices.
- **Rome** in the table of buildings names the Roman building that does the same work. **None** means that we know no equal. Some handbooks name the nearest Roman thing below the table. An agent judged this, not a source.
- **Music:** part 8 is only a start. When `docs/music/` has a note for the civilization, read it too.
- **To correct a fact,** open its source first. Add a source when you add a fact.

## The checklist of a civilization

This list has each kind of thing that a civilization can define. **When you add a new kind of thing to the game, add its line here,** and decide what each civilization gets. So an old issue learns what is new.

A civilization is one definition in `src/Play/Civilizations/<Name>.cs`, its line in `CivilizationKinds.Of`, one value in `src/Sim/Civilizations/Civilization.cs` with a new save format, one table in `src/Sim/Civilizations/Peoples/<Name>.cs` with its line in `PeopleKinds`, and its art and texts. An empty part is a **gap**. The screen shows the Roman thing there, and `CivilizationKindTests` lists each gap. A civilization with a gap is not offered to a player. To see it before that, use `--civilization=egypt` in a capture.

| Thing                 | Where                                                                                                                                                                                                                                                                   | A gap has a name in the test                        |
| --------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------- |
| Its own name          | `civilization.<Name>` in `src/Play/Words/en.json` and `es.json`, for the page of a new city                                                                                                                                                                             | A test needs it                                     |
| Buildings             | `Peoples/<Name>.cs` lists each building that they make. One that is not there does not exist for them: not in the menu, the goals or the achievements. `Models` in the definition has the models, from `art/buildings/<name>/`. A test compares each size with its site | Yes                                                 |
| Their own way         | In the same list, a building can change its site, cost, jobs or recipe. A new size changes saved cities, so choose it before a player can                                                                                                                               | No, the shared row stays                            |
| Names of the neighbor | The towns in `Peoples/<Name>.cs`                                                                                                                                                                                                                                        | A test needs one                                    |
| Places inside a home  | `src/Game/Buildings/HomePlaces.cs`: beds, seats and smoke. Look at a family at night and at a meal                                                                                                                                                                      | No. Look at it                                      |
| Places of the goods   | `src/Game/Goods/StockPlaces.cs`: a row for each model that keeps goods. They must not go through its things or fill its door. When a model needs a free strip beside its walls, add it to `Fitted` in `src/Game/Buildings/BuildingModel.cs`                             | Yes, for the walls and the room. Look at the way in |
| Names of the people   | `Names` in the definition, with the rule for a child                                                                                                                                                                                                                    | A test needs 12 of each                             |
| Names of the cities   | `Cities` in the definition: two lists, for the first and the second part of a name                                                                                                                                                                                      | Yes                                                 |
| Sound of the floor    | `src/Play/Hearing/Footing.cs`, when a floor is not of the same material as the Roman one                                                                                                                                                                                | No. Listen to it                                    |
| Names of buildings    | `src/Play/Words/en.json` and `es.json`: a key with the end `@Egypt` wins in an Egyptian city, such as `building.Hut@Egypt`. A shared text can name a building that they lack: give it such a key too                                                                    | No, the shared word stays                           |
| Achievements          | The goals are the same for all. One that names a building that they lack goes away. Only the words change: `achievement.BrickHomes@Egypt` in `en.json` and `es.json`                                                                                                    | No, the shared words stay                           |
| A land to start       | A recipe in `art/maps/recipes`, and its name and sentence. Each people can live in each land                                                                                                                                                                            | No                                                  |
| Clothes, hair, skin   | `Clothes` in the definition, its two cases in `Looks.cs`, a `Wardrobe` in `src/Game/People/Wardrobes.cs`, and the bodies in `art/people/bodies/peoples/`                                                                                                                | Yes                                                 |
| Colors of the panels  | `Palette` in the definition                                                                                                                                                                                                                                             | Yes                                                 |
| Frame of the panels   | `Frame` in the definition, and its drawing in `src/Game/Interface/MarblePlate.cs`                                                                                                                                                                                       | Yes                                                 |
| Music                 | `Music` in the definition: its name in `src/Game/Audio/MusicLibrary.cs`                                                                                                                                                                                                 | Yes                                                 |
| Horn                  | `Horn` in the definition, and its two sounds in `src/Game/Shell/CityLook.cs`                                                                                                                                                                                            | Yes                                                 |
| Special goods         | `SpecialGoods` in the definition. The rules get the good by "Add a good" in `docs/architecture.md`                                                                                                                                                                      | Yes, until the rules have it                        |
| Special knowledge     | `SpecialKnowledge` in the definition. The rules get it by "Add a piece of knowledge" in `docs/architecture.md`                                                                                                                                                          | Yes, until the rules have it                        |

These things are Roman for all, and no civilization can define them yet: the form of the goods, such as the round loaf (`src/Game/Goods/GoodMeshes.cs`), and the letters of the titles (`Style.Title`).

These kinds do not exist in the game yet. Whoever makes one of them moves it into the table: units and weapons, animals and vehicles, and the character of a neighbor.

## Compare all ten

| Civilization                    | Time          | Look from far                                                  | Special chain of goods                              | What carries and pulls                     | What it is known for                         | Special soldier           | Horn of the city                                   | Proof                                                                     |
| ------------------------------- | ------------- | -------------------------------------------------------------- | --------------------------------------------------- | ------------------------------------------ | -------------------------------------------- | ------------------------- | -------------------------------------------------- | ------------------------------------------------------------------------- |
| [Egypt](egypt.md)               | 1450-1200 BC  | Mud brick, white walls, flat roofs, sloping gate towers        | Papyrus → sheets → books. Also flax → linen         | Donkeys, horses for chariots               | Shaduf, finest linen, papyrus books          | Chariot team              | Metal trumpet with one note                        | Strong. The army is from just after the time                              |
| [Greece](greece.md)             | 500-300 BC    | Tile roofs, courts, long porches, painted marble               | Ore → clean ore → silver → imported grain           | Oxen, mules, horses                        | Theater, rule by lot, ships over land        | Hoplite                   | Salpinx, a straight trumpet                        | Strong, but much of it is about Athens                                    |
| [Carthage](carthage.md)         | 350-146 BC    | White walls, flat roofs, a round harbor                        | Sea snails → dye → purple cloth → trade             | Carts, perhaps with oxen                   | Dug harbor, ships by letters, farm book      | Numidian rider            | Trumpet. Form uncertain                            | Good for the stones. Most texts are by enemies                            |
| [The Celts](celts.md)           | 250-50 BC     | Steep thatch, oak posts, painted halls                         | Brine → salt → salted pork                          | Probably oxen                              | Mail, barrels, red enamel, ocean ships       | Noble rider               | Carnyx, a tall bronze horn with the head of a boar | Good for buildings. Few names of women                                    |
| [Kush](kush.md)                 | 100 BC-AD 150 | Round huts, white and red palaces, steep pyramids, rain basins | Ore and charcoal → iron → arrowheads. Also cotton   | Uncertain. Donkeys are our choice          | Hafir, African cotton, own script            | Archer                    | Trumpet and drums. Uncertain                       | Good for buildings. Many names are from after the time                    |
| [Aksum](aksum.md)               | AD 270-500    | Stepped stone houses with beam ends, giant stelae              | Tusk → ivory box → glass and wine                   | Oxen, donkeys                              | Giant stelae, vowel letters, ivory craft     | Clan spearman             | Cattle horn, our choice                            | Weak for clothes, music and names of women. Good for buildings            |
| [Persia](persia.md)             | 550-330 BC    | Columned halls, green gardens, blue and yellow glaze           | Barley and grapes → bread and wine → ration → post  | Horses, mules, camels                      | Relay post, ration records, garden city      | Archer with spear         | Karna, a long trumpet. Uncertain                   | Strong for work and names. Weak for common homes and women's dress        |
| [Maurya India](maurya-india.md) | 322-100 BC    | Curved thatch, arched gables, round stupas, timber walls       | Cotton → thread → cloth → muslin. Also cane → sugar | Bullocks, elephants, horses, camels        | War elephants, sugar, mirror polish          | War elephant with archers | Shell horn                                         | Good for clothes and names. The goods come from a later book              |
| [Han China](han-china.md)       | AD 25-220     | Gray tiles, red posts, tall towers with many roofs             | Ore → iron plow → wheat → flour → steamed bread     | Oxen, horses, wheelbarrows                 | Water bellows, cast iron, paper              | Crossbowman               | Wind pipe after drums                              | Strong. Some farm facts are from just before the time                     |
| [The Maya](maya.md)             | AD 250-500    | Red and white stepped temples, thatch on stone bases, tanks    | Limestone and firewood → lime → plaster → buildings | People and canoes only. No animal, no cart | Water filter, rain city, Long Count and zero | Dart-thrower              | Conch trumpet                                      | Good for buildings and water. Many things are proved only for later years |

An agent chose each time. Part 1 of the handbook gives the reason. The times do not all overlap. The game puts civilizations side by side, but part 7 of each handbook names only the neighbors that were real in its time.

## The order to build them

An agent proposes this order. It follows the wish of the person: Rome first, then the Mediterranean, the rest of Africa, Asia with India, and the Americas.

1. **Egypt.** Players know its look at once. It needs few new rules: flat roofs, linen and the flood. The models of [#56](https://github.com/guplem/Terra-Imperii/issues/56) come first here.
2. **Carthage.** It is the great neighbor and rival of Rome. It brings the sea, the harbor and trade by contract. That is the calm way to grow.
3. **Greece.** It shares tiles, columns, courts and olives with Rome, so many tools work again. For the same reason it surprises less than Carthage.
4. **The Celts.** They are neighbors of Rome too, and they live with wood, thatch and salt. The person named no region for them, so this place is only a proposal.
5. **Kush.** It opens the rest of Africa. It uses the flat roofs and gate towers of Egypt again, and it brings rain basins, iron, cotton and ruling queens.
6. **Aksum.** It needs ports, and it can use the sea of Carthage. Its stone houses and its coins are its own.
7. **Persia.** It leads from the Mediterranean to Asia. Its post stations and rations need roads and transport that work well.
8. **Maurya India.** Elephants need new bodies and movements, so they come after the simple animals. Sugar and cotton are new chains.
9. **Han China.** Almost all its models are new, and its chain of iron is the longest one.
10. **The Maya.** They have no pack animals, no carts and no metal tools. So they need other rules of transport and work, and their buildings look like no Roman model.

## Rules for all

- **One set of rules, other data.** When a handbook needs a new rule, such as a flood or a rain basin, write the rule so that others can use it.
- **Slavery and war are facts** in several handbooks. Enemies report human sacrifice for the Celts, graves show it for the Maya, and scholars debate it for Carthage. Never use any of them as a decoration or a joke.
- **Gunpowder** belongs to a later China than the Han, and to the Mongols. Name its time in the handbook, and keep it as weak as `docs/product.md` says.
- **Rome may know it too.** The table shows what each people is known for. Part 2 names the Roman equal of each building. Do not take a basic work away from Rome, such as iron.
- **Names:** no handbook has family names of the Roman kind, except Han China. Part 5 says what to show.
