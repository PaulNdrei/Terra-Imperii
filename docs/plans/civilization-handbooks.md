# Plan: ten civilization handbooks (#54)

**Why.** Rome is the only civilization. The next agents model buildings, dress people, name citizens, write music and set prices of knowledge. With no common truth, each agent invents its own Egypt. A handbook must be enough to start work, and honest about what nobody knows.

## Steps

1. One writer for each civilization, in its own file.
2. One new checker for each file. It opens each source and compares it with the text.
3. `docs/civilizations/README.md`: the table, the order, and the rules for the reader.
4. Link the folder from `docs/product.md` and the map of `AGENTS.md`.
5. Two rounds of review.

## Gaps

| #   | Gap                                                                | Proposal                                                                                                                                                                                                                                                                           |
| --- | ------------------------------------------------------------------ | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 1   | Which time for each one? Between 2000 BC and AD 500, 200-300 years | Egypt 1450-1200 BC. Greece 500-300 BC. Carthage 400-200 BC. Kush 100 BC-AD 150 (Meroe). Aksum AD 270-500. Persia 550-330 BC (Achaemenid). Han 202 BC-AD 9 (Western Han). India 350-150 BC, with the Maurya in the middle. Celts 250-50 BC (Gaul). Maya AD 250-500 (Early Classic). |
| 2   | How long is "two pages", with 10 to 14 buildings and 40 names?     | At most 1,400 words, with no count for the links. The two large parts are tables.                                                                                                                                                                                                  |
| 3   | How exact are colors?                                              | A name and a soft hex value, like `art/buildings/kit/palette.py`. The hex is a choice of the agent, and the text says so.                                                                                                                                                          |
| 4   | How does a text mark a doubt?                                      | The word **Uncertain:** before the point. Names and colors that we rebuild also get it.                                                                                                                                                                                            |
| 5   | How does a fact point to its source?                               | Numbers such as [1] in the text, and the list of sources says which parts each one supports.                                                                                                                                                                                       |
| 6   | Many museums block programs. What counts as "each link opens"?     | Use only a source that the writer opened and read in this work. A blocked page is not a source.                                                                                                                                                                                    |
| 7   | In which order do we build them?                                   | Decide after the ten texts exist. Weigh what each one shares with Rome, what new play it brings, and the wish of the person: Mediterranean, rest of Africa, Asia, Americas.                                                                                                        |
