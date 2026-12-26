# RagDoll — CHILDHOOD I
Original softly stuffed rag doll with faded blue-grey cotton dress, real folds and cloth hem, linen limbs and head, short brown yarn hair, tiny red cloth shoes, light collar and embroidery. Original gentle toy identity and palette preserved; not an enemy. One mesh, one opaque URP Lit textile atlas/material.

Reproduce from repository root with Python (Pillow + NumPy) and Blender 4.3:
```sh
out=Assets/_Game/Resources/ChildhoodIFurniture/RagDoll
python SourceAssets/ChildhoodIFurniture/RagDoll/paint.py "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/RagDoll/make.py -- "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/RagDoll/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-ragdoll-proof
```

Actual legacy source is Z-up in Blender with face +Y. Old bounding box (-.12957522,-.088632695,.0005) to (.12957522,.088632710,.393). Four existing unit-scale Surface variation placements all have local vertical offset -.00049997866m, canceling the mesh underside offset to rest on the toy-trunk lid without changing their random-choice identity. Rooms: toys-corner (2), playroom-rabbit (1), playroom-truck (1). All instances are decoration without added colliders.

The verify script renders the actual legacy and authored FBX with matching lighting and elevated camera. Unity Play Mode not run.

Final mesh: 11,324 triangles and 33,972 UV loops; complete folded hem is one continuous garment surface and hair fringe follows the actual head cap. Final FBX reimport verifies original AABB and both shoe supports.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
