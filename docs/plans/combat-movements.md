# Weapons and the movements of combat (#99)

The person wants combat in the style of Dark Souls, where the right moment counts. This change brings only what the player sees. The rules come in #59.

## What comes

1. **Weapons in the right hand** (`Tool`): gladius, training sword, spear, arrow.
2. **Things in the left hand** (a new list, `LeftHand`): large shield, small shield, bow. They sit in the hand in every movement, so no bone changes and no old movement changes.
3. **Armor** (`Wear`): helmet, leather, mail, quiver. It is a second mesh over the body. Only a soldier pays for its triangles, and the meshes of the people stay under their limits.
4. **Movements** (`Move`): ready, four steps, three cuts, a thrust, the shield (raise, hold, lower, a blow on it), the blow that stops, four dodges, two wounds, fall, lie, get up, bow (draw, aim, release), salute.
5. **The crowd chooses the arms for a spear or a bow by itself,** as it does today for a long tool. So the rules know only one name for each movement.
6. **The table of the times** is in `src/Sim/Combat`, where the rules can read it. A test compares it with the animations.
7. `PeopleDemo` shows the fighters, from outside and from the eyes.

## Decisions of an agent

- One hand holds the spear, because the left hand has the shield.
- A sword takes 0.5, 0.15 and 0.5 s, as the issue says. A spear is slower: 0.6, 0.15 and 0.6 s.
- A dodge is a short step and not a roll.
- The fall is on the back, with no blood. `Die` stays as it is.

## Checks

Tests in Python measure each movement: feet, hands, blade against ground, body and shield, and the moment of the highest speed.
