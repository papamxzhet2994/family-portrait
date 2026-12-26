# WoodBuildingBlocks — CHILDHOOD I wooden toys

Original authentic early-2000s household painted beech toy with layered woodgrain, muted lacquer, age wear and gentle physical bevels. One static mesh renderer + explicitly remapped URP Lit material, albedo and packed metallic/smoothness map. Existing room decoration identities, colliders, support coordinates and interactions are unchanged. No external assets or runtime changes.

From repository root:

```sh
python SourceAssets/ChildhoodIFurniture/WoodBuildingBlocks/paint.py WoodBuildingBlocks
blender -b -P SourceAssets/ChildhoodIFurniture/WoodBuildingBlocks/make.py -- WoodBuildingBlocks
python SourceAssets/ChildhoodIFurniture/WoodBuildingBlocks/metadata.py WoodBuildingBlocks
blender -b -P SourceAssets/ChildhoodIFurniture/WoodBuildingBlocks/verify.py -- WoodBuildingBlocks
```

Matched legacy/new Blender previews use `render.py`, same lights and camera. Reimport audit verifies actual exported FBX exact original bounding box, material remap name, nonzero geometric and UV triangle areas, manifold welded components, and support rays. Unity runtime not tested.

- Four individual rounded blocks and separate triangular roof, matching each old piece's bounds and position; floor contact exact, roof underside at original .110 m within .3 micrometre.
- Coherent original blue/red/green/ochre palette, real complete Cyrillic stenciled letters on front and digits on top, separate natural roof grain; no face-sharing UV/banding.
- 2,032 triangles, five manifold components. Actual global bounds X [-.174,.171], Y [-.135,.138], Z [0,.163] m; four base ray checks.
- Old source-prefab uses: toys-corner 3, gift-room 2, playroom-rabbit 4, playroom-truck 3; additionally one each mr-cuddles-arena, no-signal-arena, dinner-arena intentionally excluded by runtime policy.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
