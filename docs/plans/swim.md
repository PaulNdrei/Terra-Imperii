# People swim, and get wet (#247)

## The way

- **No second map.** A swim is a part of a walk. When a walk begins, `Swimming` compares the usual way with a swim: walk to a bank, swim straight, walk on. The parts on land use the same map and the same fields as everybody else. So a swim costs no new map and no new field.
- **The places** are straight lines through deep water between two open cells, in 8 directions and at most 24 m long. They depend only on the land.
- **The state** has one new record on a swimmer (`Swim`), and one on a wet person (`Wet`).
- **Work and needs** ask for the way on foot, as before. So each errand has a way back with a load, and nobody waits on the other bank.
- **Somebody whom the player led to a place with no way on foot** puts down the load and swims home.

## Who swims (agent)

- Only with no good in the hands, no shield and no cart. A tool or a weapon goes on the belt.
- From 8 years. The old and the hurt are slower.
- In winter, a person swims by free will only when the way around is very long. The player can always do it.

## Wet (agent)

- After a ford only the legs, after a swim the whole body. It dries with time, and fast at a fire.
- In winter a wet body loses more warmth, but the water alone never takes the last of it.

## Steps

1. [ ] Rules: the swim, who swims, the water in direct control.
2. [ ] Rules: wet, dry, cold.
3. [ ] The clip, the height of the body, the wet look and the drops.
4. [ ] Texts, the panel, the reason with a load, the building place without a way.
5. [ ] `docs/product.md`, `docs/architecture.md`, pictures, motion, 20 seeds.
