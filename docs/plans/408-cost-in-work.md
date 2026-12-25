# The cost of a building in work (#408)

The player chooses a place with the eyes. So the price of a place must be there before the click: how much work people have with the way of the goods and with the building.

## Parts

1. `src/Sim/Costs`: the estimate (`CostEstimate`), the count of the true work at each site (`SiteWork`), and the site that goes first (`FirstSite`).
2. The order `GoFirst`, with its check, its bytes and its test of bad orders.
3. `bun run measure-rules --costs=20`: the estimate against the truth in 20 games.
4. `src/Play`: the words of the time, the sign in a price, the lines of a site and of a ready building, the button "First".
5. `src/Game`: the pointer, the menu, the panel of the selection.

## Decisions of an agent

- The time is always "for two people". One fixed number of people makes two places easy to compare.
- Below half a day, the text says hours, because roads and huts would all be "half a day".
- The menu opens before a place exists. So it says "from", with the way zero.
- Coins stay out: #353 brings them, and it waits for this issue.
- The count lasts as a part of the ready building. A cell of a road or a canal forgets it, because a city has hundreds.
- "First" has the key R, which a site did not use. Hungry and cold homes still come before it.
