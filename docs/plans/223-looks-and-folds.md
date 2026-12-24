# Plan of #223: people look at each other, and clothes have soft folds

## Looks

- `src/Play/Gaze` has the thinking, with no Godot: `Attention` chooses whom a person looks at and for how long, and `NeckTurn` moves the neck, the head and the eyes softly to it.
- `src/Game/People/CrowdGaze.cs` gives each near person the people around, once in each picture. Only a person of 60 pixels or more does it.
- The head turns on top of the animation. The eyes go first, through two free numbers in the row of the person.

## Folds

- A new `art/people/bodies/folds.py` gives the depth of the folds at each place of the cloth. All cloth that hangs, and the shoulders, use it at level 0.
- A stripe down the front is a part of the cloth with another color, so it cannot break.

## Decisions of an agent

- A person who sleeps, dies, fights, runs, eats, lifts, or carries on the shoulder keeps the head of the animation. So does the body that the player leads, because the player chooses where it looks.
- A look at somebody who passes is short, and a person looks at the same one only once. A talk has longer looks with breaks.
- The limit of triangles goes up only for level 0, the people of very near.
