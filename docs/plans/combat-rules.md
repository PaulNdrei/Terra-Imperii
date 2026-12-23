# Plan: the rules of combat and of military jobs (#59)

The issue has the wish and the limits. This file has the gaps, and the decision of an agent for each one. It goes away
before the merge.

## The parts

| Part                  | Content                                                                                 |
| --------------------- | --------------------------------------------------------------------------------------- |
| `Combat/Weapons`      | The table: spear, sword, sling, a tool, and bare hands. One shield.                     |
| `Combat/Fighting`     | Breath, and the check and the start of the three new deeds: `Strike`, `Guard`, `Dodge`. |
| `Combat/CombatSystem` | After `ActionSystem`: finds all hits of the tick first, and then applies them together. |
| `Combat/Wounds`       | The wound, how it heals, and the death.                                                 |
| `Combat/Duty`         | The military jobs, as orders `StartDuty` and `EndDuty`.                                 |
| `Combat/FightSystem`  | The automatic fighter and its fear. It starts the same deeds as a player.               |
| `Combat/Drills`       | The training ground.                                                                    |
| `Diplomacy`           | `War`, `Aggressor`, and the price of an attack without a war.                           |

## Gaps and decisions

1. **Where do weapons live?** The rules have only stores and workplaces. A weapon is a good. The training ground keeps the
   weapons, four of each kind, as a workplace keeps its tools. Stores do not take them. Nobody makes weapons yet.
2. **How does a hand hold them?** A weapon is the load of one hand. A shield takes the place of the tool. So the rules of
   the hands stay as they are, and a person with a sword cannot carry a log.
3. **Who strikes first in one tick?** Nobody. The rules collect all hits, and then apply them. Else the person with the
   lower number wins.
4. **Which way does a person look?** The rules know no direction of a body. So the act has it: the place of the blow, of
   the shield or of the step.
5. **Who is an enemy?** There is no war today. A `War` between two cities is a component of its own entity. Without it,
   only a person who struck one of ours in the last minute is an enemy.
6. **The price of an attack without war:** trust falls, a grievance of a new kind begins, and the second attack or a death
   closes the doors. Presents pay for it, as they pay for trees. No messenger comes for it.
7. **Fear:** a person with little health, or alone against three, runs home. The others let a running person go.
8. **A person who is struck and has no military job** runs home. The neighbor has no soldiers in this issue. Its rules can
   give the same orders later: `OrderSystem.Give(world, new StartDuty(...), city: neighbor)`.
9. **The body of a soldier:** soldiers eat, drink and sleep as all others do, and go back to their job after it.
10. **An attack on a building** is refused. No rule says what a weapon does to a wall. Soldiers can escort a building.
11. **The sling** throws pebbles that lie everywhere, so it needs no ammunition. A stone flies in the rules, so that a dodge
    and a wall count.
12. **The menu does not offer the training ground.** It waits for the screen of the next issue, as the school does.
