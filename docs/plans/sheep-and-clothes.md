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

## Gaps

| Gap                                       | Decision |
| ----------------------------------------- | -------- |
| What do people without warm clothes lose? | open     |
| Does the neighbor also keep sheep?        | open     |
| When does the notice about clothes come?  | open     |
| What happens to a flock with no shepherd? | open     |
