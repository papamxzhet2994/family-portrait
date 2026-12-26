# PlushFox — CHILDHOOD I
Original stitched childhood plush fox: softly stuffed asymmetric torso, cream belly and cheek panels, folded small paws, curved fabric ears and swept tail with light tip, matte button eyes and sparse embroidery. Rust-colored brushed cloth, faded cream textile, dark velvet accents and button material share one original albedo/metallic-smoothness atlas and one opaque URP Lit material.

Reproduce from repository root with Python (Pillow + NumPy) and Blender 4.3:
```sh
out=Assets/_Game/Resources/ChildhoodIFurniture/PlushFox
python SourceAssets/ChildhoodIFurniture/PlushFox/paint.py "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/PlushFox/make.py -- "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/PlushFox/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-fox-proof
```

Actual legacy source is Z-up in Blender with face +Y. Old bounds (-.20829652,-.20837611,.015) to (.10895096,.13069247,.36993247), matched within 3e-8 m. Original seated body support at .015m preserved; center ray confirms .0150000006m. The seven existing unit-scale Surface variation placements all have local vertical offset -.014999971m, canceling the mesh underside offset to rest on the toy-trunk lid without changing their random-choice identity. Rooms: toys-corner (2), gift-room (1), playroom-rabbit (2), playroom-truck (2). All instances are decoration without added colliders. One mesh, 11,452 triangles, 34,356 valid UV loops, minimum area 3.04e-11m².

The verify script renders the actual legacy and authored FBX with matching lighting and elevated camera. Unity Play Mode not run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
