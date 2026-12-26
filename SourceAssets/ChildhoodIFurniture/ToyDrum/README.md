# CHILDHOOD I: Rope-tension wooden toy drum

A small hand-painted bent plywood drum with subtle barrel curvature, muted oxblood shell, profiled blue-green hoops, warm aged hide membrane, actual continuous three-strand-shaped zigzag cotton rope and rolled brass tension eyelets. No loose sticks or props. Original +Y-front Z-up Blender orientation and exact legacy bounds (-.15952438116,-.15952435136,0)..(.15952438116,.15952441096,.204). Existing room placement and any parent collider unmodified. Flat base support preserved for placement on toy trunk lids.

Rebuild and verify from repository root:
```sh
A="$PWD/Assets/_Game/Resources/ChildhoodIFurniture/ToyDrum"
python SourceAssets/ChildhoodIFurniture/ToyDrum/paint.py "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/ToyDrum/make.py -- "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/ToyDrum/verify.py -- "$A/Model.fbx"
```
Actual reimport: 7672 triangles, one normalized UV atlas/material, 0 zero-area triangles, 0 nonmanifold edges after 0.1 micrometer weld, 9 exact flat base and 9 membrane-height contact rays. Unity runtime not executed.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
