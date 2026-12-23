# Plan: a page that shows how the city changes (issue 90)

**Wish:** the player enjoys the city that they design, sees what goes well, and understands a problem while there is still time.

## Parts

1. `src/Sim/History`: `GoodsLog` counts each good that appears or goes away. `CityHistory` keeps the samples and the marks. `HistorySystem` writes them.
2. `src/Play/History`: the charts, the sentences, the reasons and the problems of the four pages.
3. `src/Game/History`: the panel and the charts.

## Gaps and answers

| Gap                                    | Answer                                                                                                                                                         | Origin                         |
| -------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------ |
| How do older samples become fewer?     | A sample is a photo with totals since the start, so to drop one loses no birth and no loaf. 96 stay: the last 32, the first, and older ones at even distances. | agent                          |
| Are the goods of a site a stock?       | No. The top bar and `Pantry` already count them as used.                                                                                                       | `CityGoods`, `Pantry.Count`    |
| Goods that a neighbor brings or takes? | Two counts of their own, so the sum is exact.                                                                                                                  | agent                          |
| Which marks?                           | New buildings (no roads), a hunger and a winter with frozen people. 48 stay, and the first of each kind stays for ever.                                        | issue, limits by agent         |
| Which city?                            | Only the one of the player. Nobody reads the other one.                                                                                                        | `NoticeSystem`                 |
| What opens the page?                   | A button in the top bar and a free key.                                                                                                                        | `src/Game/Interface/AGENTS.md` |
| What does a sentence compare?          | Now with the start of the chosen time, and it says which.                                                                                                      | issue                          |
