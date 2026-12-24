# Plan: one table for animals, carts and boats (#151)

One table holds everything that carries goods. The first row is the hand cart. #61 adds the donkey and the ox cart, and #101 adds the boat, each as a row.

## The parts

1. **`src/Sim/Transport/CarrierKinds.cs`**: one row for each carrier, with its load, its speed, its ground, who pulls it, what it eats and where it rests.
2. **`Carrier`**: the only component. It holds the kind, the home, the leader, the load, and the place of its poles. The entity also has a `Position`, the middle of the axle.
3. **`PeopleKind.Carriers`**: which carriers a people has. Rome has the hand cart. Egypt has none until the donkeys of #61. The Maya will have none.
4. **`Errand.By`**: the carrier of a haul, or 0 for the hands. The same `Haul`, `Take` and `Put` work with hands and with a cart. New deeds: take the poles, let go.
5. **`Ways`**: the same search with another map of costs for each ground. Wheels cannot go over steep land, through trees, through a ford or into a house. They like roads.
6. **Picture**: a model from a Blender script, wheels that turn with the way, the load on the bed, and a person who pulls.
7. **By hand**: the player leads a person who takes the poles, loads, pulls, unloads and lets go. A right click on a cart sends somebody to it. The panel of a cart says who leads it, what is in it and where it goes.

## Gaps and decisions, all by an agent

| Gap                                                                    | Decision                                                                                                                                   |
| ---------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------ |
| Where does a cart come from?                                           | Each ready store has one, as each sheepfold has its flock. The store already costs wood, so nobody needs a workshop for carts.             |
| Is the cart free?                                                      | Yes. The first village shows a cart in the first minute, and the player learns nothing new for it.                                         |
| When does the city use it?                                             | When the whole job with the cart, with the way to it and home again, is a quarter shorter than with hands.                                 |
| How much fits in it?                                                   | Four loads of a strong person, of one good.                                                                                                |
| How fast is it?                                                        | Slower than a person with free hands, and much slower on grass than on a road.                                                             |
| What happens when the leader dies, sleeps, is hungry or gets an order? | The cart stays where it is with its load. The next free person brings the load in, by the poles, or by hand when no way for wheels exists. |
| Where does an empty cart go?                                           | Home, beside its store.                                                                                                                    |
| What if a building goes up where a cart stands?                        | People push it out of the way. A cart never stops a building.                                                                              |
| What if its store goes away?                                           | The cart stays in the city. The next store without a cart takes it.                                                                        |
| Egypt                                                                  | Handbooks name donkeys and no carts for goods. So it has no carrier until #61, and its people carry by hand.                               |

Delete this file before the merge.
