# Plan: sheep, wool and warm clothes (issue 62)

## Why

Winter must feel different to a city that prepared for it. The player sees the way of a good from a living animal to the back of a person. Citizens need heat: fuel at home, and clothes outside.

Two pull requests, as the issue asks:

1. **The rules**, with simple pictures. The two buildings wait outside the menu (`BuildMenu.NotYet`), as the school does, so that no release shows half of the feature.
2. **The models, the living flock, the cloaks and the menu.** This one closes the issue.

## The chain

| Step      | Rule                                                                                                      |
| --------- | --------------------------------------------------------------------------------------------------------- |
| Sheepfold | One job. It has 12 sheep from the day that it is ready.                                                   |
| Day       | From spring to autumn, the shepherd leads the flock to grass, at noon to water, and home before night.    |
| Fleece    | It grows while the flock eats. Two good days fill it. A flock without water grows it at half of the pace. |
| Spring    | The shepherd shears each sheep once. A full fleece gives 3 units of wool, so a flock gives 36 in a year.  |
| Weaver    | One job. 1 wool makes 1 set of clothes.                                                                   |
| Person    | Fetches one set from a store or the weaver, and puts it on. It holds two years.                           |

60 people need 30 sets in a year.

## Decisions of agents

The issue says that people without clothes go home to the fire often, "as today". The code says something else: with wood at home, a person loses 320 of 1,000 points of warmth on a winter day, and goes to the fire only below 300. So nobody goes home by day.

- **Clothes give, and nobody loses.** With warm clothes, a person loses almost no warmth outside and works for longer in the winter evening. Without them, all is as today. A new penalty would burn more logs or slow the first winter, and the issue wants neither.
- **The neighbor keeps no sheep now.** Its mayor has a fixed list, and it loses nothing without clothes.
- **The notice** comes in summer as advice and in autumn as a warning, from the second year on.
- **A flock with no shepherd goes home alone** and waits there. No sheep dies.
- **A new flock has half of its fleece,** so the first clothes come soon after the first spring work.
