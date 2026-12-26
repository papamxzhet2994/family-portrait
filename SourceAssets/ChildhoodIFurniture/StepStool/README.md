# CHILDHOOD I: Step stool

Two-step household stool, with worn sage painted plywood cheeks, arched foot reliefs, broad birch treads with genuine routed corners, profiled back stretcher and dark recessed joinery. The original upper seat and lower step geometry/height is preserved (top .4775 m, lower .2475 m); exact legacy evaluated bounds `(-.2125,-.21,0)..(.2125,.26,.4775)` in Blender +Y front Z-up. The three existing StepStool placements are in keepsake-room, playroom-rabbit, sonya-window. Existing room colliders/placement/transforms are unrelated to this render-only replacement.

Rebuild and verify from repository root:
```sh
A="$PWD/Assets/_Game/Resources/ChildhoodIFurniture/StepStool"
python SourceAssets/ChildhoodIFurniture/StepStool/paint.py "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/StepStool/make.py -- "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/StepStool/verify.py -- "$A/Model.fbx"
```
One authored UV atlas, unique URP Lit surface remap (packed R metallic / A smoothness). Reimport 5036 triangles, no nonmanifold edges after 0.1 micrometer weld, normalized UVs, no zero-area triangles, fifteen seat/step contact rays preserve original heights. Unity Play Mode not executed.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
