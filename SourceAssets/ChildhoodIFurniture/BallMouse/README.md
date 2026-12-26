# BallMouse — CHILDHOOD I computer set

Original modeled early-2000s household PC peripheral with warm aged ivory ABS and muted dark-grey controls. Each generated replacement is static, one mesh/one URP Lit material, textured atlas with original painted details. No animations, colliders, gameplay scripts or imported third-party assets. Replaces only existing surface decorator, using legacy local orientation and exact evaluated bounds. Original slot choices/transforms remain untouched.

From repository root, render and verify:

```sh
python SourceAssets/ChildhoodIFurniture/BallMouse/paint.py BallMouse
blender -b -P SourceAssets/ChildhoodIFurniture/BallMouse/make.py -- BallMouse
python SourceAssets/ChildhoodIFurniture/BallMouse/metadata.py BallMouse
blender -b -P SourceAssets/ChildhoodIFurniture/BallMouse/verify.py -- BallMouse
```

Matched proof uses the real legacy and generated FBX, identical Blender camera/lighting. Native Unity run not performed. Verification imports actual FBX and compares every AABB axis against legacy, checks triangle areas, UVs and manifold geometry after weld, and raycasts physical supports.

- Continuous curved ABS body and two contoured dark paddles, rubber ball/socket, skid pads, molded cable relief and continuous sculpted rubber cord along the original four-point footprint. The original faces +Y and routes cord toward -Y; this orientation is preserved so existing desk composition stays intact.
- AABB X -.086803779 to .033, Y -.141918406 to .044783641, Z .002196995 to .058 metres; 2,316 triangles, 14 welded closed parts, five underside support rays.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
