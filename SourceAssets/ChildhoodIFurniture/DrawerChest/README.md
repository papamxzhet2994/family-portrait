# CHILDHOOD I: Drawer chest
Original bespoke Blender mesh/texture source, not a reskin of the primitive FBX.
Four closed drawers, inset shadow gaps, veneered profiled panel fronts, 8 brass
bail handles with mount plates, turned wooden feet and a molded solid top.
The original legacy furniture remains unchanged; the room's authored collision,
positions/options and top placement plane remain untouched.

Rebuild (from repository root, Blender 4.3):
```sh
python SourceAssets/ChildhoodIFurniture/DrawerChest/paint.py Assets/_Game/Resources/ChildhoodIFurniture/DrawerChest
blender -b -P SourceAssets/ChildhoodIFurniture/DrawerChest/make.py -- "$PWD/Assets/_Game/Resources/ChildhoodIFurniture/DrawerChest"
```
Original Blender-oriented footprint min (-.625, -.275, 0), max (.625,.300281,.9525),
+Y front, Z up; standard Blender FBX -Z forward/Y up for import.
Original flat top at .9525 m supports existing statically placed objects.
The generated textures encode original color, local wear and grain. Packed map
R is metallic and A is smoothness (linear, non-sRGB).

Repeat-import geometry validation:
```sh
blender -b -P SourceAssets/ChildhoodIFurniture/DrawerChest/verify.py -- "$PWD/Assets/_Game/Resources/ChildhoodIFurniture/DrawerChest/Model.fbx"
```
Final reimport: 7440 triangles, one material & UV channel, all polygon normals
nonzero, no degenerate triangles or nonmanifold edges after exact-position weld.
Unity Play Mode has not been run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
