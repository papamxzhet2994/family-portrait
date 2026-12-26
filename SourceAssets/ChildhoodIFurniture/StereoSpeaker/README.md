# StereoSpeaker — CHILDHOOD I
Household 2-way vintage hi-fi enclosure. Intact oak-veneered cabinet, genuinely bored front baffle, cast driver rims, soft rolled rubber surrounds, paper cones and domed dust caps; visible fasteners, small maker badge, rear terminal mount. This is not the broken speaker inventory pickup. Single mesh, one opaque URP Lit atlas/material.

Reproduce from repository root with Python (Pillow + NumPy) and Blender 4.3:
```sh
out=Assets/_Game/Resources/ChildhoodIFurniture/StereoSpeaker
python SourceAssets/ChildhoodIFurniture/StereoSpeaker/paint.py "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/StereoSpeaker/make.py -- "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/StereoSpeaker/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-speaker-proof
```

Actual legacy source is Blender Z-up, front +Y. Old bounding box (-.1465,-.125,0) to (.1465,.18611908,.526), matched to ≤6e-8m. Driver centers z=.172 and .383m preserved. 11,216 triangles, 33,648 UV loops in range; min area 3.84e-10m². 15 upward raycasts across the underside retain original flat contact plane z=0. The 10 fixed placements in five first-floor rooms are six floor unit scale and four furniture surface scale .82. All existing model instances are layer 9 non-collider decoration. No original serialized placement, child transform or collider changed.

The verify script renders the actual legacy and authored FBX with matching lighting and elevated camera. Unity Play Mode not run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
