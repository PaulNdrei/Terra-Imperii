# Trees that are beautiful from near (#222)

## Wish

The person wants a game with no finish that looks cheap. A tree from near looks like camouflage cloth, because the shader paints large hard spots on large flat faces. From the normal height it is good, and it must stay so.

## Gaps and decisions (all by an agent, because nobody can answer in a cloud session)

- **How to draw leaves from near?** With real small leaves in the mesh: thousands of small colored faces that lie on the crown like tiles on a roof. `docs/look.md` forbids image textures, and a `discard` is slow on Intel Arc.
- **Which trees get it?** Only the nearest ones: a new first detail, up to about 24 m. The details behind it keep their mesh and their distances.
- **What happens to the spots?** From near, they become small and soft. They go over to the spots of today with the distance, so the view from the normal height does not change.
- **The character:** each of the six shapes gets its own form of leaf and its own direction. The issue names four. The ash and the fir stand between them, so they need it too.
- **The change between two details:** the shader already mixes them pixel by pixel in 0.4 s. The new detail must have the same outline and the same average color as the next one.
- **The bushes** use the same shader, so they also get the small soft spots.

## Steps

1. Tests: the triangles of each detail, the outline and the average color of two neighbor details, and leaves that point the right way.
2. The spots in `foliage.gdshaderinc`.
3. The leaves of each kind.
4. Pictures of all kinds in summer, autumn and winter, and ten pictures in a row.

## Missing in the cloud

No FPS. The director measures them on the computer of the person.
