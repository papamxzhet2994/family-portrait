# Childhood I – Satchel
Vintage olive leather school case with blue-gray canvas fold-over top, curved padded grip and a pair of pierced straps with brass buckle frames. Built as an original Blender 4.3 mesh; seeded albedo and packed metallic/smoothness atlas, one renderer/URP material. Existing Stage04 Personal/Satchel only; no cinematic SchoolSatchel or pickup changes.

## Rebuild
From the repository root:
```sh
python SourceAssets/ChildhoodIFurniture/Satchel/paint.py Assets/_Game/Resources/ChildhoodIFurniture/Satchel
blender -b -P SourceAssets/ChildhoodIFurniture/Satchel/make.py -- Assets/_Game/Resources/ChildhoodIFurniture/Satchel
python SourceAssets/ChildhoodIFurniture/Satchel/import_metadata.py .
blender -b -P SourceAssets/ChildhoodIFurniture/Satchel/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-satchel-proof
```

Actual legacy/new FBX world bounds within 9e-9 m; 9,688 tris, minimum area 9.429e-8 m², finite normalized UVs, no nonmanifold edges after exact weld, all seven bottom contact rays preserved. Existing 5 references: hall-clock and hall-shoes (surface choice alongside handset/glasses, on bench), keepsake-room, sonya-stacks, sonya-window (fixed floor beside chest). No added components, no new colliders or gameplay. Matched camera Blender reimports only; Unity runtime not tested here.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
