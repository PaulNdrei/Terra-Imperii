# Work follows what the city needs (issue 175)

The wish: a city that does the sensible thing by itself, so that the player shapes it and does not repair it.

## Steps

1. A program plays 20 seeds with a good and a careless player. Run it on `main` first.
2. The rules know what is plenty and what is short (`Work/Supply.cs`). A camp and a quarry stop at plenty.
3. New hands go first to what is short, and food comes before all.
4. Old piles call louder, until somebody comes.
5. One choice for each kind of work: more, normal or less. An order, a component, a save format.
6. The choice is on the page of the city and on the workplace.
7. The advice looks at the stock first.

## Gaps and decisions (all by an agent)

- **What is plenty of wood?** The logs that the sites still need, one winter for each home, and 40 to build with. 20 homes give 140.
- **What is a kind of work?** One type of workplace, because the page of the city already has one line for each type.
- **What does "more" change?** This work gets people first, after hunger, and the city keeps twice as much. "Less" means one person for each workplace, and half as much.
- **Can "less" starve the city?** It is the wish of the player, so it wins. One person stays.
- **The person whom the player gave a job** keeps it, as today.
- **The neighbor** has the same rules, always with the normal choice. Its limits for a trade of wood must follow the new plenty.
