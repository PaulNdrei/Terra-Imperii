# Plan for #241: every view of a wood inside the limit

Measured in the view of Latium (2,470,000 triangles, 2,770 draw calls):

- 1,163,000 triangles are trees that the eye sees. 27,800 of 28,900 are farther than 225 m, with 26 triangles each, in 1,700 draw calls.
- Near trees and bushes outside the picture cost about 330,000.
- 512,000 are shadows, and many of them never reach the picture.
- 383,000 are the ground.

## Decisions of an agent

1. The card gets only the copies in the picture. For a shadow, the space of the picture grows to the sun. The rule is in `src/Play/Details`, so a test proves it.
2. The seen trees stand in tiles of 128 m. The shadows keep tiles of 64 m, because the sun draws each tile up to four times.
3. Trees farther than about 600 m get a fifth detail with half the triangles. There a tree is about 12 pixels high.
4. The limits of `scripts/capture.ts` stay.
5. CI gets the heaviest known view.
