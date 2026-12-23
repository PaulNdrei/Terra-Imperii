# Plan: the rules stay fast with a thousand people (issue 95)

One small PR for each step, as the issue asks.

1. **The measure.** `bun run measure-rules` runs a grown city with 100, 300 and 1,000 people. The hash proves that the rules stay the same.
2. **One PR for each gain,** the most expensive system first: `ActionSystem`, `PlanSystem`, `HomeSystem`.
3. **The guard.** A test counts the new bytes of each tick. It does not depend on the clock.

## Decisions of an agent

- **The city has a neighbor.** A usual game has one, and then each question about an owner costs more.
- **A new home and a road every 30 seconds.** A change of the map is the most expensive thing for the walkers.
- **A copy of the world after each tick is part of the tick.** The game makes one for the screen.
- **The city is built at once, not grown.** Hours of play are too long for a measure.
- **The program is in `test/measure`.** The tests use the same city.
