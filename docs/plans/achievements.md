# Plan: achievements in branches, and a profile (#53)

## Parts

1. `src/Sim/Achievements`: the table (`AchievementKinds`), the components (`Earned`, `SafeTime`) and `AchievementSystem`, which looks every 10 seconds. A new save format with an empty step.
2. `src/Play/Achievements`: the progress and the texts, the names of cities, the profile (join, file, export, import), and the queue that writes it beside the picture.
3. `src/Game/Achievements`: the page, the plate of the reward, and the page of the win. The pause menu and the start menu open the page.

## Gaps, and the choice of the agent

1. **The conditions.** Each one is a count with a goal, so the page can always say how much is missing. Each one stays possible for ever: an accident in the first year must not close a branch.
   - Welfare: 1 well, 20 people with a home, food for some days, a year with no death of hunger, thirst or cold, 5 homes near a temple and a market, 30 happy people, 75 happy people.
   - Families: 1 birth, 5 newcomers, 30 people, 10 births, a living grandparent with a grandchild, 50 people, 100 people.
   - Crafts: 1 working wood camp, bread from the field to the oven, each kind of workplace with a worker, 50 pieces of road, 5 brick houses, a master, a city of brick.
2. **The name of the city.** The profile must keep it, but a city has no name today. A Latin name comes from the number of the city, so it is always the same.
3. **The win.** The plate of a normal achievement never stops the game. A complete branch opens one page that stops the time, when the player holds nothing and leads nobody. "Stay in the city" goes on.
4. **An old save** gets all at one look, so one message has all of them.
5. **The profile gets everything that an opened city has,** not only the news. So a full disk or a damaged file never costs an achievement for ever.
6. **The page of the profile** is in the start menu and behind a button of the page of the city.
