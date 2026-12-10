# The Tower: authored settlement surfaces

These original overhead albedo maps are material inputs, not cut-out isometric tile pictures. Runtime Godot meshes provide all heights, placement footprints and directions. They do not replace buildings, props, bridges or power-plant models.

| PNG | Runtime footprint and repeat |
| --- | --- |
| GrasslandAlbedo.png | Flat settlement ground, 1 world unit per grid cell. Two scale/angle material samples blend along the world surface to hide repeats; the result blends into adjacent biomes. |
| DirtPathAlbedo.png | The existing grid road mesh masks end, straight, corner, junction and crossing pieces. Three-world-unit material repeat; the same world samples meet at both sides of each connection. |
| RiverCurrentAlbedo.png | Wet cells are still four across per station, and the banks/bridge approaches use the actual map edges. Shader advects the material and keeps its phase continuous around a bend. |
| PavedRoadAlbedo.png | Alternate presentation on the same one-cell road geometry, including all junction masks. QA switches the surface only; no new road mode on the regular menu. |
| RiverbankAlbedo.png | Wet-cell bank slopes and dry lips only; world coordinates blend between bends. Height-based damp tint darkens the bottom without changing the wet or bridge masks. |

Each texture is filtered with mipmaps and blended near repeat edges; import and visual coverage are separate from testing whether the grid meshes actually meet. No existing save layout, walkability or placement rules depend on the textures. Camera captures and test workflow on this branch are QA only.
