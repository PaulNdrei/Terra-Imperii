# Water that is a joy to look at (#198)

**Wish:** the person wants a finish that feels professional. The river must look like water, not like paint.

| Gap                         | Decision of an agent                                                                                     |
| --------------------------- | -------------------------------------------------------------------------------------------------------- |
| Which map is this land?     | The rules compare the heights with each map. The saves do not change.                                    |
| Where are the colors?       | One row for each place in `src/Play/Maps/WaterLook.cs`. A land with no name has the colors of the Tiber. |
| How does the river flow?    | The shader blurs a noise along the direction that `flow_map` already has. It works in a canal too.       |
| How does the bank bend?     | A noise takes the thin water away beside the shore. The rules and the ways of people do not change.      |
| What does the water mirror? | The sky of the hour as before, and on High also the dark shape of the bank and its trees.                |
| What does Low get?          | The new colors and banks, but no new reads of pictures. `PictureDetails` decides it.                     |
