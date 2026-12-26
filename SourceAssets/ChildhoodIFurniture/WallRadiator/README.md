# WallRadiator renovation for CHILDHOOD I
Old source: `Assets/_Game/Art/Environment/Stage04/Architecture/WallRadiator.fbx`, one WallDecoration placement in sonya-window (layer 9; no collider, no interaction). Existing room transforms and original FBX left unchanged. This authored asset uses +Y front, Z up, the same pivot and exact legacy geometric extents. It has twelve rounded sectional castings with open interior through-holes, real collector collars, curved supply/return elbows and a little spoked shutoff valve. Original layered procedural paint/cast-iron atlas includes mottled enamel and surface metallic/smoothness map. One mesh and one opaque URP Lit material, explicit FBX remap; no scripts, colliders, gameplay, or light components.

## Reproduce
From repository root, render in Blender 4.3:
```sh
D=Assets/_Game/Resources/ChildhoodIFurniture/WallRadiator
S=SourceAssets/ChildhoodIFurniture/WallRadiator
python "$S/paint.py" "$D"
blender -b -P "$S/make.py" -- "$PWD/$D"
blender -b -P "$S/verify.py" -- "$PWD/$D/Model.fbx"
```
Original bounds (x/y/z) min (-.63860738,-.02199995,.01499997), max (.52999997,.17500007,.50499999); reimported max absolute error below 5e-8 m. 13,268 triangles, 6,704 vertices, zero degenerate triangles or nonmanifold edges after exact-position weld, 39,804 finite UV loops. Unity runtime not executed.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
