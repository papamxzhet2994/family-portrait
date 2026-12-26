# PocketRadio
Hand-authored compact amber Bakelite pocket set, following the original Stage04 household radio proportions rather than the separate collectible radio. Rounded moulded housing with dark flange, recessed 72-hole pressed grille (actual open perforations and charcoal cloth backing), sea-green analog Cyrillic band scale and individual red indicator, ribbed volume knob, raised top switches and three-stage nickel telescopic aerial. Original 1536×1024 albedo and metallic/smoothness atlas, one material/renderer.

Legacy: Stage04/Electronics/PocketRadio.fbx, Blender +Y front, Z up.
Reimported AABB min (-.16250981, -.0395, ~0), max (.115, .079, .35636702) m. Original broad supporting underside preserved at z≈0, with five independent contact raycasts. Original aerial reaches the same farthest extent and height. Geometry is static and visual-only; no new collider, script, animation or pickup logic.
Serialized use count: 18 exact FBX instances in 11 ordinary Childhood I rooms: gift-room 1, living-after 1, living-set 2, photographs-wall 1, playroom-rabbit 1, playroom-truck 1, sonya-stacks 3, sonya-window 2, televisions-single 2, televisions-twins 2, wardrobes 2. All have empty added component lists and use existing surface slots. The runtime substitution must use the explicitly approved legacy mesh-bounds fit rather than adding collisions.

Blender validation: 8,368-triangle manifold mesh after 1e-7 weld (4,086 vertices, 12,552 edges), finite UV in [0,1], all triangle areas ≥3.06979e-8 m², matching before/after camera and lights with original Household atlas. Unity runtime check still required.

From repo root:
```sh
python SourceAssets/ChildhoodIFurniture/PocketRadio/paint.py Assets/_Game/Resources/ChildhoodIFurniture/PocketRadio
python SourceAssets/ChildhoodIFurniture/PocketRadio/import_metadata.py "$PWD"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/PocketRadio/make.py -- "$PWD/Assets/_Game/Resources/ChildhoodIFurniture/PocketRadio"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/PocketRadio/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-radio-proof
```

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
