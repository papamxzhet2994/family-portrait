# ShoeBench
Original authored timber model for the first-floor entrance halls. A mortised frame, tapered square legs, shaped apron rails, four open shelf boards and a flat profiled seat keep the household bench recognisable. Warm honey seat, dark timber, hand-worn directional grain and peg details are modeled/textured from scratch.

* Legacy asset: Stage04/Furniture/ShoeBench.fbx. Blender +Y front, Z up.
* Reimported dimensions: 1.020 × .420 × .4775 m, same local AABB/pivot as legacy.
* Three serialized uses: hall-clock (1), hall-shoes (2). Original placements and colliders must remain intact.
* Top contact plane is .4775 m, preserving the existing CanvasShoes (.478 m) and randomized satchel/handset/glasses (.480 m) decor heights.
* Finished mesh: one renderer, one material, 8,708 triangles; albedo and metallic/smoothness atlas, original UVs.
* Validation: reimport and RayCast contacts; welded topology has no open/nonmanifold edges; all triangle areas are positive and UVs finite in [0,1]. Same-camera Blender renders are a stand-in for the still-required Unity runtime check.

Regenerate from repo root:
```sh
python SourceAssets/ChildhoodIFurniture/ShoeBench/paint.py Assets/_Game/Resources/ChildhoodIFurniture/ShoeBench
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/ShoeBench/make.py -- "$PWD/Assets/_Game/Resources/ChildhoodIFurniture/ShoeBench"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/ShoeBench/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-shoebench-proof
```

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
