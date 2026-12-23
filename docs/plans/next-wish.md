# Plan: there is always a next wish (#178)

After the goals, the plate offers up to three wishes. The player follows one or none.

## Parts

1. `src/Play/Wishes/`: the thinking, with no Godot. `PeopleWishes` finds what families lack and a real place for it. `WishList` keeps the offers, the wish that the player follows, and the one that is done now.
2. `src/Game/Interface/WishPlate.cs`: the plate with the three wishes, the followed one and the thanks.
3. A small feast at the place: people cheer, petals fall, a ring of light, a sound.
4. The save keeps the followed wish, in the header.
5. Tests, a robot game, texts in both languages, the web page.

## Gaps and decisions (all by an agent)

- **In the rules or on the screen?** On the screen. A wish changes nothing in the world, so two computers need not agree, and no new save format is needed.
- **Which wishes do people have?** The good reasons of the mood that a family lacks and that a building gives: water near home, a temple, a market, a comfortable home. A person in danger wishes for none of them, because the warnings on the right speak then.
- **Is it possible?** The search looks for a place where the rules allow the building and where it helps enough homes. With no place, there is no wish. `Placement.Check` also refuses what a people does not know or build, so #147 and #149 need no change here.
- **When is it done?** When half of the homes that asked have it. So a player can choose another place than ours.
- **Which achievement?** The one of a branch that is nearest to its end. Up to two wishes of the people come first, and achievements of other branches fill the plate.
- **Knowledge:** #149 is not merged, so the third kind waits.
- **Everything is done and everybody is content?** The plate says so. It is never empty.
- **The player closes the plate:** a small button stays in its place, so the choice is not for ever.
