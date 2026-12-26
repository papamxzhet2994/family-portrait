# CHILDHOOD I: Bedside cabinet

Original Blender mesh and texture authoring for the legacy Stage04 bedside cabinet.
The original shallow top drawer over a small cupboard is retained, with a centered
drawer pull and offset cupboard pull; the new silhouette includes recessed framed
panels, solid stile and rail joinery, inset side veneer, visible door hinges, antique
brass drop pulls, turned timber feet and layered shelf molding. Light varnished
walnut top and warmer panels contrast with darker carcass timber. No extra props.
The old collider, layout, and externally placed phone, lamp, and books stay intact.

Rebuild (from repository root, Blender 4.3):
```sh
python SourceAssets/ChildhoodIFurniture/BedsideCabinet/paint.py Assets/_Game/Resources/ChildhoodIFurniture/BedsideCabinet
blender -b -P SourceAssets/ChildhoodIFurniture/BedsideCabinet/make.py -- "$PWD/Assets/_Game/Resources/ChildhoodIFurniture/BedsideCabinet"
```
Original Blender-oriented footprint min (-.29,-.245,0), max (.29,.2893,.718),
+Y front, Z up; standard Blender FBX -Z forward/Y up for import.
The flat .718 m tabletop preserves existing decoration placement. The generated
1024 px albedo atlas and packed R metallic / A smoothness linear map are unique.
One URP Lit material, explicitly remapped on FBX import.

Reimport geometry validation:
```sh
blender -b -P SourceAssets/ChildhoodIFurniture/BedsideCabinet/verify.py -- "$PWD/Assets/_Game/Resources/ChildhoodIFurniture/BedsideCabinet/Model.fbx"
```
Reimport result: 4264 triangles, one material & UV channel, all polygon normals
nonzero, no degenerate triangles or nonmanifold edges after exact-position weld.
Unity Play Mode has not been run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
