# Potted aloe / CHILDHOOD I
Original household aloe in aged dark terracotta. Nine mature fleshy, curved, asymmetrically splayed blades with tapered tips, shallow upper channels and raised lower keels, real subtle serrated margins, and two juvenile inner blades. Wheel-thrown pot includes rolled thick ceramic rim, natural slight irregularity, foot profile and complete interior cavity; granular uneven potting soil is actually recessed. Old green and reddish-brown color family, narrow-to-wide silhouette, direction and overall envelope are retained. The leaf envelope alone is fitted to old AABB so the pot and foot proportions remain undistorted. No external model or artwork.

From repo root:
- `python SourceAssets/ChildhoodIFurniture/PottedAloe/make_texture.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/PottedAloe/make_aloe.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/PottedAloe/audit_aloe.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/PottedAloe/render_comparison.py -- before /tmp/fp-aloe-before.png` (and equivalent after command).
- `python SourceAssets/ChildhoodIFurniture/PottedAloe/make_metadata.py` reproduces stable Unity metadata and material remaps from the existing templates.

One static mesh 9,744 triangles, 29,232 finite valid UV corners, two explicit URP material remaps sharing 1024x512 authored albedo and normal. Reimport of actual old/new FBXs verified exact evaluated envelope within 4.47e-8m, no degenerate triangles (minimum area 3.61e-8m²), no open/nonmanifold edges after 0.1µm weld. Five ceramic foot support probes at center and ±.04m hit Z=0 exactly. Twelve soil probes .11496–.11768m; corresponding rolled rim probes .145m. Original pot base radius .064m, rim diameter .20m, and rim height .145m are not subjected to leaf-envelope scaling.

Six serialized ordinary references: living-set two, photographs-wall, sonya-stacks, sonya-window and wardrobes one each. Five low shelf slots at (.22,.89,-.04), independent living-set surface slot (5.64,.966,-4.51), root translation negligible .0000000149m. No arena instances. Existing art root, slots and gameplay are unchanged; no new collider, animation or scripts. Native Unity play mode has not been run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
