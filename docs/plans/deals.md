# Deals about peace, tribute, land, goods, knowledge and people (#186)

## The rules (`src/Sim/Deals`)

- `Deal`: who proposes, who answers, what each side gives, a last day for an ultimatum. Each side gives a list of `DealPart`.
- `DealKinds`: one row for each kind of part: how often, how long, what a broken one costs. Trade is a row too.
- After a yes, each part becomes a `Promise` with its own state. The deal is over when all promises are kept.
- `DealJudge`: what the neighbor thinks of a deal, and what it wants in its place.
- `Proposals`: what the neighbor proposes. It takes the place of a visit, so no more messengers come.
- `DealSystem`: answers messengers, sends teachers and families, looks if promises are kept.
- Orders: `ProposeDeal`, `EndDeal`.

## Decisions of an agent

- A lasting part lasts one year. There is no number to set.
- A neighbor answers at once at its store, and our messenger brings the answer home. Its counter proposal waits on the page.
- A broken deal: a grievance, less trust, and all other cities trust the breaker less. A broken peace closes the doors.
- Peace binds both sides, whoever gives it.
- Land is about one building of a guest: the owner takes it away, or the host gives the place for ever.
- An ultimatum that nobody meets begins a war on its last day. The neighbor sends one only behind closed doors and after an attack that nobody paid for. A war ends when the doors open.
- The page offers no ultimatum of the player, because no screen offers a fight yet.
- The knowledge is off in the game (#149), so its row shows only when it is on. The robot game turns it on with an option.
