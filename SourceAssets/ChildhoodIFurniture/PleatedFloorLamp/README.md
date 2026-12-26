# PleatedFloorLamp
Hand-authored vintage domestic floor lamp, preserving the original warm cream fabric shade, aged brass upright and dark walnut foot. Twenty-eight genuine tailored fabric folds with rolled hem and inner lining, softly varied cloth shape and original woven fabric atlas. Open upper shade with real frosted visual bulb and slender wire stays, original lower diffuser disc shape recreated as annulus around the pole. Profiled turned walnut foot with dark felt underside, aged brass bead/socket and slender shaped brass stand with turned collars.

Legacy: Stage04/Electronics/PleatedFloorLamp.fbx, Blender Z up.
Reimported AABB min (-.337, -.32855046, ~0), max (.337, .32855093, 1.780) m, matching legacy within 2.4e-7m. Pleated crests follow the old 14-sided radial envelope, preserving old shade radius and top height rather than increasing its lateral footprint. Original flat supporting base preserved; nine independent downward support rays checked from below at z≈0 within 8e-8m. A vertical central ray through the open shade reaches the actual visual bulb at z=1.641. 13,008 triangles, one mesh/material and original 2048×1024 albedo and metallic/smoothness atlas; no emission. Welded after 1e-7 merge: 6520 vertices /19512 edges, all manifold and finite UVs, min triangle area 5.02115e-8 m².

Serialized use count: five exact FBX instances, living-after 1, living-set 1, photographs-wall 1, playroom-rabbit 2. All fixed one-choice kind:6 Light slots, empty added component lists and no colliders. Existing RoomBuilder Lamp creates separate sibling point light (z offset -.36, height 1.45–1.55, room-specific color, intensity and range, shadows None). Keep the original root and sibling Light unchanged. The static visual replacement contains no Unity Light component, collider, emission, scripts or changes to lighting. Runtime must explicitly permit visual-only legacy mesh-bounds fit within Light slots.

Actual matched Blender camera and lights use original Household atlas on old FBX and authored URP material approximation on new FBX. Unity rendering still needs native verification.

From repo root:
```sh
python SourceAssets/ChildhoodIFurniture/PleatedFloorLamp/paint.py Assets/_Game/Resources/ChildhoodIFurniture/PleatedFloorLamp
python SourceAssets/ChildhoodIFurniture/PleatedFloorLamp/import_metadata.py "$PWD"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/PleatedFloorLamp/make.py -- "$PWD/Assets/_Game/Resources/ChildhoodIFurniture/PleatedFloorLamp"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/PleatedFloorLamp/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-floorlamp-proof
```

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
