# StackingRings — CHILDHOOD I wooden toys

Original authentic early-2000s household painted beech toy with layered woodgrain, muted lacquer, age wear and gentle physical bevels. One static mesh renderer + explicitly remapped URP Lit material, albedo and packed metallic/smoothness map. Existing room decoration identities, colliders, support coordinates and interactions are unchanged. No external assets or runtime changes.

From repository root:

```sh
python SourceAssets/ChildhoodIFurniture/StackingRings/paint.py StackingRings
blender -b -P SourceAssets/ChildhoodIFurniture/StackingRings/make.py -- StackingRings
python SourceAssets/ChildhoodIFurniture/StackingRings/metadata.py StackingRings
blender -b -P SourceAssets/ChildhoodIFurniture/StackingRings/verify.py -- StackingRings
```

Matched legacy/new Blender previews use `render.py`, same lights and camera. Reimport audit verifies actual exported FBX exact original bounding box, material remap name, nonzero geometric and UV triangle areas, manifold welded components, and support rays. Unity runtime not tested.

- Real turned beech base and rounded center peg, four individually manifold annular rings in original red/ochre/blue/green order with physical bore; no opaque central discs. Subtle lacquer chips and grain, smooth convex edges. The closed ring profile is UV-unwrapped along its arc; no collapsed flat faces.
- 7,768 triangles, six manifold components. Actual bounds X ±.142, Y ±.13843976, Z [0,.278] m; five base support ray checks, five unobstructed bore rays per ring (20 total), four annulus support hits. Bore radius .0355 m, peg maximum .034 m; four rings rest with ≤.2 mm spacing.
- Old source-prefab uses: toys-corner 2, gift-room 1, playroom-rabbit 1, playroom-truck 1.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
