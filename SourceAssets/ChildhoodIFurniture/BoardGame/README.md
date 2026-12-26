# BoardGame — CHILDHOOD I
Original worn household family boardgame modeled from the old Stage04/Toys/BoardGame footprint. Rounded, layered timber case with molded walnut perimeter and true inlaid 8×8 veneer checker surface. Three individually turned wooden chess pawns, in original ivory/ebony/ivory colors and exact original arrangement. No added pieces or clutter. One static mesh renderer, one explicit URP Lit material, authored albedo and packed metallic/smoothness atlas, no imported assets, no runtime logic.

From repository root:

```sh
python SourceAssets/ChildhoodIFurniture/BoardGame/paint.py
blender -b -P SourceAssets/ChildhoodIFurniture/BoardGame/make.py
python SourceAssets/ChildhoodIFurniture/BoardGame/metadata.py
blender -b -P SourceAssets/ChildhoodIFurniture/BoardGame/verify.py
```

Matched before/after `render.py` imports the actual legacy or new FBX with identical Blender camera and lighting. Native Unity run not performed.

Audit:
- 6,204 triangles, six manifold welded closed parts, one non-degenerate atlas UV layer, no zero-area geometric or UV triangles.
- Original evaluated bounds X ±.19 m, Y ±.155 m, Z .0005–.089 m exactly preserved. Five board support raycasts remain at .0005. Original board playing surface .036 m.
- Original three pawn centers (+.126,-.08), (+.036,+.08), (-.11,+.056), each radius .015 and height .053 m exact, original colors based on actual old texture/UV sampling.
- Sixty-four rays on actual new playing-surface triangles interpolate real UVs and sample new texture: 32 burgundy and 32 light squares, alternating in exact old parity.
- Old source-prefab GUID c6a7dae57ce140ea88ce7b84b81e807c appears in five nonboss room instances: challenge-rehearsal 1, gift-room 1, playroom-rabbit 2, playroom-truck 1; all authored Floor decor labels.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
