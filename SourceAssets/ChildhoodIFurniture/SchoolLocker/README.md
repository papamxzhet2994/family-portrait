# CHILDHOOD I: Storage-paper utility locker

A single industrial sheet-steel locker with folded side/top edges and a recessed door, actual three vent apertures with folded louver hoods, tubular grip, lock barrel, hinge leaves and a small recessed document holder. Worn blue-grey paint and natural localized rust. Exact legacy Blender Z-up, +Y-front bounds (-.31,-.225,0)..(.31,.2812812924,1.86). Existing one placement in storage-paper room (not School I); no placement or collider changes.

Rebuild:
```sh
A="$PWD/Assets/_Game/Resources/ChildhoodIFurniture/SchoolLocker"
python SourceAssets/ChildhoodIFurniture/SchoolLocker/paint.py "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/SchoolLocker/make.py -- "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/SchoolLocker/verify.py -- "$A/Model.fbx"
```
Actual final FBX reimport: 4592 triangles, one UV atlas/material, 0 degenerate triangles, 0 nonmanifold edges after 0.1 micrometer weld, exact top supports (9 rays), open ventilation slots (9 rays). Unity Play Mode not executed.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
