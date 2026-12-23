# The building models

- `kit/` holds the shared tools: palette, walls, roofs, doors, furniture, goods, stages and baked shadow. Each other script is one building.
- `bun run models [name]` writes `src/Game/Buildings/Models/<name>.glb`. The same script always gives the same file. Commit both.
- **Look at each change.** Run `bun run blender -b --factory-startup -P art/buildings/preview.py -- <name> outside open near inside stages`. Open the pictures in `captures/`. The view `street` shows all buildings together.
- In a script, the front looks to -y and z is up. In Godot, the front looks to +Z.
- **Objects:** `Body`, `Roof` (the game hides it), `Interior` (small things that the game can hide from far away) and `Stage1` to `Stage3`. The end walls of a roof belong to `Roof`.
- **Markers:** `Door`, `Store`, `Work1` and up, `Bed1` and up. A person at a marker looks to its +Z.
- **Colors:** the vertex colors are sRGB numbers. In Godot, use a material with `VertexColorUseAsAlbedo` and `VertexColorIsSrgb`. The material inside the file shows no color in Godot.
- **Limits:** `test/unit/scripts/models.test.ts` holds the triangle limits. A tiled roof is the most expensive part. Larger tiles or `join` make it cheaper.
