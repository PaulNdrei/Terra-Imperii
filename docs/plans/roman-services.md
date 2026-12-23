# Plan: four Roman buildings for the coming rules (#97)

The rules of knowledge (#60) need a school. The rules of combat (#59) need a place to train. Baths and a theater make a city worth living in. This change adds only models, so the game plays as before.

## The models

A cell of the game is 2 m wide. A model may be 0.8 to 1.12 times its size to fit.

| Model             | Cells | Form                                                                                   |
| ----------------- | ----- | -------------------------------------------------------------------------------------- |
| `school`          | 4 x 4 | One room, open to the street under a porch. A teacher's chair and eight pupils.        |
| `baths`           | 5 x 6 | Changing room, cold, warm and hot room in the order of a visit. Furnace at the back.   |
| `theater`         | 8 x 7 | The seats rise in a half circle around the orchestra. A low stage with a painted wall. |
| `training-ground` | 7 x 6 | A yard with a fence, posts to hit, a weapon rack and a small roof with water.          |

## Gaps and their answers

- **How to name places for pupils, bathers and guests?** The tests allow only `Door`, `Store`, `Work`, `Bed` and `Window`. So all places are `Work1` and up. The people who do the work come first, then the guests. The pull request lists the numbers.
- **How does a person reach a seat?** The walk test allows a step of 0.35 m. So the rows of the theater rise less than that, and the pupils have low benches.
- **What does the game hide in a theater?** `Roof` must exist. It is the roof of the stage building.
- **Where do shared new pieces go?** Into the script that needs them. A change of `kit/` makes all models old.
- **Does the menu offer them?** No. They get no `BuildingType` until their rules exist.

## Steps

1. The tests: the four names in the lists of `models.test.ts`.
2. One commit for each model with its script, and at least two rounds of better looks.
3. The Roman street, the pictures, the reviews.
