# WritingDesk
Original authoring for CHILDHOOD I, not an external stock model.

Recreate:
```bash
python SourceAssets/ChildhoodIFurniture/WritingDesk/paint.py Assets/_Game/Resources/ChildhoodIFurniture/WritingDesk
blender -b -P SourceAssets/ChildhoodIFurniture/WritingDesk/build.py -- "$PWD"
```

The generated FBX retains the evaluated min/max of the original Stage04/Furniture/WritingDesk asset in Blender coordinates; Z is up and +Y is the drawer front. Standard Blender axis conversion (-Z forward, Y up), one mesh, one material. Its horizontal top surface is at .795 m and matches the original footprint; existing computers, lamps, decorations and collisions remain. The separately authored material is assigned by explicit Unity GUID remap; texture atlas is original procedural art, no downloaded content.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
