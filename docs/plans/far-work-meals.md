# People eat and drink before a long walk to work (#371)

- **Motive:** a far quarry must give stone in the first hour. The player followed the goals, and sees people who walk all day for nothing.
- **Cause:** `NeedPlan` looks at the hunger only when it is low (400), and never at the way to come. The water has the same fault: on land 13, a digger leaves with 758 and turns back after 750 ticks of work.
- **Rule:** when a person without an errand gets a new one, `NeedPlan` looks at the way to its first place.
  - Who would arrive below `Low` serves the body now.
  - Who would arrive with too little for half of the daylight serves the body too, but only when the food or the water is nearer than the work.
  - A carrier needs only the way, because the goods in the hands go home anyway.
  - A city with food for less than a day keeps its last bread, as today.
- **Gaps:** what "a normal day" is. An agent decided: the daylight (4,000 ticks). Sleep and the way home take the rest.
- **Proof:** `FarWorkTests`, one digger on land 13, the first hour on 13 lands, `measure-rules --seeds=60 --years=5`.
