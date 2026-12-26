# FoldedBlankets — CHILDHOOD I
Original folded household bedding stack in the legacy brown wool, faded sage cotton and slate-blue plaid palette. Rounded soft cloth profiles, visible pinched folds, individual woven textures, continuous rolled cloth front hems replace original blocky slabs and straight bright rods. One mesh and one opaque URP Lit atlas/material with woven normal relief.

Reproduce from repository root with Python (Pillow + NumPy) and Blender 4.3:
```sh
out=Assets/_Game/Resources/ChildhoodIFurniture/FoldedBlankets
python SourceAssets/ChildhoodIFurniture/FoldedBlankets/paint.py "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/FoldedBlankets/make.py -- "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/FoldedBlankets/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-blankets-proof
```

Actual legacy source is Z-up in Blender with fold edge +Y. Legacy bounds (-.2125,-.1555,.001) to (.2105,.168,.225). Three original blanket envelopes are 421×311, 395×289, 369×267mm, respectively offset (-.014,.011) and (-.028,.022) above the base. Original vertical support levels .001 and .225 retained with broad flat support regions. Actual old/new FBX pass 81 matching top-grid probes and 77 base probes.

5,796 triangles, 17,388 UV loops, minimum area 4.33e-7m². Eight unit-scale Layer 9 no-collider original model placements in hall-clock, televisions-single, storage-paper, storage-stacks (2), wardrobes, televisions-twins, hall-shoes; local y=-.0009999797 cancels old .001m base. Existing surfaces: hamper .468m, washer .873m, bench .471m or floor. No gameplay, room prefab, slot or placement modifications.

Matched renders use actual legacy and authored FBX with identical lighting and elevated camera. Unity Play Mode not run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
