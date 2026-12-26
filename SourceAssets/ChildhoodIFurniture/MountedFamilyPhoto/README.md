# MountedFamilyPhoto — CHILDHOOD I
Original aged walnut profiled wall-mounted frame with stepped molding, inset backing board, warm archival paper mount, recessed metal hanger and original photograph. The photo is **not generated or replaced with another family**: the legacy material points to `Assets/_Game/Art/Textures/V4 Family Print.jpg` (GUID c08178ccbc814dadb8c17aaaf153b440, 640×300). The new matte print material retains that same texture and full-image UV orientation; four family members remain visible, with exact source-image aspect ratio. No glass overlay or distracting reflection. No new collider or runtime logic.

From repository root:

```sh
python SourceAssets/ChildhoodIFurniture/MountedFamilyPhoto/paint.py
blender -b -P SourceAssets/ChildhoodIFurniture/MountedFamilyPhoto/make.py
python SourceAssets/ChildhoodIFurniture/MountedFamilyPhoto/metadata.py
blender -b -P SourceAssets/ChildhoodIFurniture/MountedFamilyPhoto/verify.py
```

Matched before/after `render.py` imports the actual legacy/new FBX with identical Blender camera/light and original portrait. Native Unity run not performed. The metadata script resolves the original material directly from project assets (or git blob in a sparse local checkout).

Audit:
- 1,820 triangles; five closed, manifold welded components; one valid UV layer with positive UV and geometric triangle areas, two explicit URP material remaps.
- Exact legacy evaluated bounds X ±.265 m, Y .002–.070 m, Z 0–.300 m. +Y front, old origin and rear wall mount contact preserved. Five actual rear rays hit .002 m.
- Original full UV/art orientation retained (front +Y, mirrored X: +X is left of image), print .4558 × .21365625 m without stretching; 35 actual face rays confirm unobstructed recessed photo at Y=.0643 m, with frame relief .0057 m. The existing texture GUID is explicitly linked, opaque matte material with specular/reflections disabled.
- Legacy source GUID e3fff9a6674444eab597427167543546 used in 9 nonboss WallDecoration instances: photo-event (2), keepsake-room (1), photographs-wall (4), hall-shoes (1), living-set (1). 12 additional boss-arena uses (mr-cuddles/no-signal/dinner 4 each) are intentionally excluded by runtime policy.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
