# Kitchen round table
Replaces only the visual shell for the Stage04 single-pedestal KitchenRoundTable; old gameplay colliders and interaction anchors remain under the legacy root. The actual original FBX's evaluated bounding box is used to scale the authored mesh. Full flat circular surface at 0.79 m in Blender's Z-up authoring space; no props, no animation, no colliders. Export to normal Unity Y-up import coordinates. Geometry uses an eased laminated lip, turned pedestal, stepped plinth, hardwood support gussets, and separate surface and rim UVs.

Build from repo root with Python (Pillow and NumPy) and Blender 4.3:
```sh
python SourceAssets/ChildhoodIFurniture/KitchenRoundTable/paint.py Assets/_Game/Resources/ChildhoodIFurniture/KitchenRoundTable
blender -b --python SourceAssets/ChildhoodIFurniture/KitchenRoundTable/build.py -- "$PWD"
```

All veneer and varnish maps are original deterministic procedural textures, with restrained scratches, broken water rings and variable worn finish. `TableSurface` uses red=metallic (0), alpha=smoothness; import as linear data. The FBX explicitly remaps one material, `FPR_KitchenRoundTable`, to URP Lit; use existing meta GUIDs. No external assets.

Blender 4.3.2 FBX reimport: 8,336 triangles; one UV channel and material; minimum triangle area 4.02e-6 m²; zero degenerate triangles and nonmanifold edges; difference in evaluated bounding extremes below 0.000001 m. Unity runtime performance and the shop placement interaction must be checked in Unity; Blender's same-camera asset comparison is not a Unity gameplay capture.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
