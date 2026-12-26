# EmptyPictureFrame — CHILDHOOD I
Empty vintage domestic walnut frame, four genuine mitered rails with hand-planed outer roll, stepped inner recess and narrow polished wood lip; two small rear hanging tabs. No glass, photograph, paper, backing plane or additional object across the central opening. One mesh and one opaque URP Lit wood/brass atlas/material.

Reproduce from repository root with Python (Pillow + NumPy) and Blender 4.3:
```sh
out=Assets/_Game/Resources/ChildhoodIFurniture/EmptyPictureFrame
python SourceAssets/ChildhoodIFurniture/EmptyPictureFrame/paint.py "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/EmptyPictureFrame/make.py -- "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/EmptyPictureFrame/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-empty-frame-proof
```

Actual legacy source is Z-up in Blender with front +Y. Old bounds (-.239,-.0015,-.001) to (.239,.068,.517), reimported new within 4.1e-9m. The central aperture (x +/- .183, z .051-.465) remains genuinely open. Twenty-five front-to-back rays in actual old and new FBX pass without occlusion. All eight old and new back-contact probes hit matching side-rail wall offset -.0015m and top/bottom offset 0m. 2,128 triangles, 6,384 valid UV loops, minimum area 2.68e-7m².

Ten fixed Layer 9 WallDecoration instances have no added components or colliders. Seven nonboss instances: photo-event, curse-faded-mirror, wardrobes, photographs-wall (2), lost-corner, living-set. Three boss arena instances (mr-cuddles-arena, no-signal-arena, dinner-arena) are outside the current first-floor nonboss art integration scope. Original placement scales 1 and 1.32 remain. The adjacent 1.64x MountedFamilyPhoto and 1.32x EmptyPictureFrame in PhotoWall have a conservative 0.000685m horizontal AABB gap using original dimensions/offsets and absolute yaw projection; the exact authored old AABB cannot make this clearance worse. All room prefabs untouched.

Matched renders use actual legacy and authored FBX with identical wall, lighting and elevated camera. Unity Play Mode not run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
