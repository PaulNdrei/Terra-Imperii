# Plan: the people of Egypt, Greece and Carthage (issue 106)

**The wish:** a player knows from far whose people they see. The peoples feel very different, and the Romans stay as they are.

## Decisions of an agent

1. **Each people has its own model file** (`egypt.glb`, `greece.glb`, `carthage.glb`) with six bodies, the common skeleton and no animations. The Roman bodies already use 3,512 of 3,700 triangles, because the graphics card also reads the hidden options. So new clothes in the same mesh would need a higher limit. With an own file, the limit stays, a Roman city pays nothing, and `people.glb` stays the same byte for byte. The armor does the same today.
2. **The game reads the file of a people when the first person of it comes.**
3. **`Look` gets the field `Clothes`.** `Looks.Of` is already the common function. It gets three more choosers.
4. **Egypt gets its clothes now,** because its definition exists. Greece and Carthage have no definition yet, so only the picture option `--looks=` shows them.
5. **A neighbor still wears blue and green,** also when it is one of the new peoples. The cut and the hair say the people, and the color says whose city it is.
6. **`Hat` means "against the sun"** in each people: a linen headcloth in Egypt, a wide felt hat in Greece, a pointed cap in Carthage.
7. **Armor goes over the new clothes too,** so a body keeps the Roman width where armor can lie.

## The clothes

| People   | Men                                                      | Women                                                     | Children                 | Old people                    |
| -------- | -------------------------------------------------------- | --------------------------------------------------------- | ------------------------ | ----------------------------- |
| Egypt    | bare chest, white kilt, sash, black wig, broad collar    | long narrow dress with two straps, long wig, broad collar | side lock, short linen   | longer kilt, gray hair, shawl |
| Greece   | tunic with no sleeves, pins, folds, patterned border     | peplos with a second fold over the hips, hair in a cloth  | short tunic, curls       | long tunic, cloak, long beard |
| Carthage | long robe with no belt and long sleeves, cap, full beard | long robe, smooth veil, earrings, necklace                | short tunic with no belt | long robe, mantle, long beard |

## Steps

1. Tests of the looks and the files. 2. Bodies and clothes. 3. The game: files, choosers, `--looks`. 4. Pictures, motion, review.
