# CornerDisplayCabinet
Hand-authored display cabinet for CHILDHOOD I, preserving the original asymmetric trapezoid. Solid walnut panels and hardwood framing, profiled crown and plinth, inset lower door with arched raised field, curved brass pull, upper glazed leaves and angled glazed return. Three existing internal shelf heights remain .800, 1.200, 1.560 m; the case has a fitted cap. No invented decorative clutter or new collision.

Legacy: Stage04/Furniture/CornerDisplayCabinet.fbx, Blender +Y front, Z up.
Reimported AABB min (-.450, -.210, .030), max (.4505, .2142813, 1.930) m; same local pivot and envelope to sub-micrometre tolerance. Serialized usage: photographs-wall, one fixed placement, active non-trigger BoxCollider. No external props reference its top. Three raycasts into the top return 1.92999995 m.

One opaque renderer (7416 triangles) and one glazed renderer (404 triangles); 1024² original walnut albedo and metallic/smoothness atlas, one premultiplied URP clear glass material (alpha .10, smoothness .69, no depth write or shadow caster). Glass can be compared in Blender using the single-frontface transparent approximation. Both FBX meshes reimport watertight after a 1e-7 merge, finite UVs in [0,1], minimum triangle area > 2.269e-7 m². Same-camera Blender proof uses the actual old Household atlas with matched light/camera. Unity verification is still required.

From repo root:
```sh
python SourceAssets/ChildhoodIFurniture/CornerDisplayCabinet/paint.py Assets/_Game/Resources/ChildhoodIFurniture/CornerDisplayCabinet
python SourceAssets/ChildhoodIFurniture/CornerDisplayCabinet/import_metadata.py "$PWD"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/CornerDisplayCabinet/make.py -- "$PWD/Assets/_Game/Resources/ChildhoodIFurniture/CornerDisplayCabinet"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/CornerDisplayCabinet/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-display-proof
```

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
