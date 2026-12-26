# WoodToyTrain
Handcrafted vintage single wooden locomotive, retaining the original green boiler, ochre cab, red chassis, brown roof, dark wheels and exposed wood hubs. Turned smooth barrel, carved contrasting bands and rounded front smokebox, real hollow chimney, small carved dome, three original wheel pairs with recessed faces, curved timber roof, actual side/rear cabin apertures and structural corner posts. No additional coach, rope, animation, interaction or enemy/pickup logic.

Legacy: Stage04/Toys/WoodToyTrain.fbx, Blender +Y locomotive front, Z up.
AABB preserved: min (-.11025, -.186, ~0), max (.11025, .155, .264) m. Six wheel centers x=±.0875, y=.099/-.004/-.108, radius .049. All 12 independent downward references checked from beneath across six wheel treads at z≈0. Three independent horizontal rays traverse both true side windows; rear open window ray reaches front cab bulkhead (-.081 Y); chimney top ray reaches actual bore bottom (.222 Z) rather than an opaque fake top. 11,916 triangles, one mesh/material and original 2048×1024 albedo, metallic/smoothness atlas, all finite UV and positive triangle areas; welded topology manifold after 1e-7 merge (6,032 vertices / 17,874 edges, min triangle area 2.6217e-7 m²).

Serialized use count: four original FBX instances, toys-corner 2, playroom-rabbit 1, playroom-truck 1. All four are kind:2 Floor four-choice slots and have empty added component lists. None is a chest-lid surface variant. Preserve the seed choice and original root; specifically approved legacy mesh-bounds fit rather than adding collisions. RoomDressing hide-lid logic does not apply to these floor slots; no prefab/runtime edits in the patch.

Actual matching camera and lights use original Household atlas on the old FBX and authored URP atlas approximation on the reimported new FBX. Unity rendering still needs native verification.

From repo root:
```sh
python SourceAssets/ChildhoodIFurniture/WoodToyTrain/paint.py Assets/_Game/Resources/ChildhoodIFurniture/WoodToyTrain
python SourceAssets/ChildhoodIFurniture/WoodToyTrain/import_metadata.py "$PWD"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/WoodToyTrain/make.py -- "$PWD/Assets/_Game/Resources/ChildhoodIFurniture/WoodToyTrain"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/WoodToyTrain/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-train-proof
```

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
