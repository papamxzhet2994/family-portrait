# CHILDHOOD I: television stand
Original Blender-authored open two-tier household television console. Broad
silhouette kept recognizable; rounded walnut shelf profiles, shaped side cheeks
with true through-cut ventilation slots, low curved aprons, rear stretcher,
turned slightly canted feet, and discrete brass fasteners are all modeled.
The console atlas is generated solely from original procedural fiber/wear fields.

Z up, +Y front, Unity FBX -Z forward / Y up. Legacy full bounds
(-.430,-.275,0) .. (.430,.255,.528) m; unchanged floor and upper .528 m
and lower shelf .276 m contact planes. Existing televisions, radios and speaker
placements remain independent of this renderer and their colliders/room slots
stay original. No new colliders or gameplay logic are included.

Rebuild (from repository root, Blender 4.3):
```sh
python SourceAssets/ChildhoodIFurniture/TelevisionStand/paint.py Assets/_Game/Resources/ChildhoodIFurniture/TelevisionStand
blender -b -P SourceAssets/ChildhoodIFurniture/TelevisionStand/make.py -- "$PWD/Assets/_Game/Resources/ChildhoodIFurniture/TelevisionStand"
blender -b -P SourceAssets/ChildhoodIFurniture/TelevisionStand/verify.py -- "$PWD/Assets/_Game/Resources/ChildhoodIFurniture/TelevisionStand/Model.fbx"
```
The 1024² albedo and packed metallic/smoothness map (R/A, linear) are authored
together with the atlas UVs. Explicit URP material remap retains one renderer
and one texture atlas. Final FBX reimport: 6612 tris, no degenerate triangles,
no nonmanifold edges after exact-position weld, 29 supporting-plane BVH rays.

The included render.py produces matched Blender orthographic previews,
with positional arguments path, albedo, packed-surface (or '-'), output.
Native Unity Play Mode was not executed.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
