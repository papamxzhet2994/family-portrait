# LaundryHamper — CHILDHOOD I
Old household woven laundry basket crafted with 24 split-willow vertical uprights, 17 continuous alternating over-under courses, four binding strips and two interlacing rolled rim cords. Warm aged straw, darker binding, pale sage fabric insert. Real weave geometry uses a single combined mesh and opaque URP Lit atlas/material; no added handles or clutter outside the legacy silhouette. Original pale green folded laundry insert has the exact flat .468m support underneath the separate FoldedBlankets prop.

Reproduce from repository root with Python (Pillow + NumPy) and Blender 4.3:
```sh
out=Assets/_Game/Resources/ChildhoodIFurniture/LaundryHamper
python SourceAssets/ChildhoodIFurniture/LaundryHamper/paint.py "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/LaundryHamper/make.py -- "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/LaundryHamper/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-hamper-proof
```

Actual legacy source is Z-up in Blender. Legacy bounds (-.2359347194,-.2359346449,0) to (.2359347194,.2359347939,.49). Twenty-five downward probes on x/y grid [-.12,-.06,0,.06,.12] in both legacy and authored FBX hit the original cloth surface .468m; nine upward probes preserve base z≈0. Optimized final mesh 21,988 triangles, 65,964 UV loops in range. Three original fixed solid furniture placements: storage-paper (2), storage-stacks (1), existing nontrigger box colliders preserved, no extra collider or placement behavior.

The verify script renders the actual legacy and authored FBX with matching lighting and elevated camera. Unity Play Mode not run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
