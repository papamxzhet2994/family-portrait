# TypewriterKeyboard — CHILDHOOD I computer set

Original modeled early-2000s household PC peripheral with warm aged ivory ABS and muted dark-grey controls. Each generated replacement is static, one mesh/one URP Lit material, textured atlas with original painted details. No animations, colliders, gameplay scripts or imported third-party assets. Replaces only existing surface decorator, using legacy local orientation and exact evaluated bounds. Original slot choices/transforms remain untouched.

From repository root, render and verify:

```sh
python SourceAssets/ChildhoodIFurniture/TypewriterKeyboard/paint.py TypewriterKeyboard
blender -b -P SourceAssets/ChildhoodIFurniture/TypewriterKeyboard/make.py -- TypewriterKeyboard
python SourceAssets/ChildhoodIFurniture/TypewriterKeyboard/metadata.py TypewriterKeyboard
blender -b -P SourceAssets/ChildhoodIFurniture/TypewriterKeyboard/verify.py -- TypewriterKeyboard
```

Matched proof uses the real legacy and generated FBX, identical Blender camera/lighting. Native Unity run not performed. Verification imports actual FBX and compares every AABB axis against legacy, checks triangle areas, UVs and manifold geometry after weld, and raycasts physical supports.

- Standard 104 relief keycaps arranged with separate main block, navigation cluster, number pad and status LEDs; original model's reversed-looking spacebar now correctly faces +Y with bilingual legends.
- AABB X ±.245, Y ±.085, Z .001–.0615 metres (actual reimport difference within 1.3e-8 m); 10,276 triangles, 111 welded connected parts, five underside rays at original support.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
