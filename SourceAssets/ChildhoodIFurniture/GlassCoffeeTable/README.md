# GlassCoffeeTable — CHILDHOOD I

Original geometric replacement for Stage04/Furniture/GlassCoffeeTable. A warm, dark walnut early-2000s household table, with a solid shaped aperture surround and stepped rounded edges, sculpted turned legs and a profiled lower magazine shelf. The glass is a beveled thick inset pane, not a painted green wooden slab. All wood, brass and roughness artwork is created by the seeded atlas script from scratch. No downloaded assets.

## Rebuild

From repository root, `dir=Assets/_Game/Resources/ChildhoodIFurniture/GlassCoffeeTable` and run:

```bash
python SourceAssets/ChildhoodIFurniture/GlassCoffeeTable/paint.py "$dir"
blender -b -P SourceAssets/ChildhoodIFurniture/GlassCoffeeTable/make.py -- "$(realpath "$dir")"
python SourceAssets/ChildhoodIFurniture/GlassCoffeeTable/import_metadata.py "$PWD"
blender -b -P SourceAssets/ChildhoodIFurniture/GlassCoffeeTable/verify.py -- "$(realpath "$dir/Model.fbx")"
```

The FBX has two mesh renderers with stable names `FP_GlassCoffeeTable_WoodFrame` and `FP_GlassCoffeeTable_Pane`, explicit URP material remaps. Wood/glass use separate materials so the glass does not depend on opaque submesh sort order. Glass uses URP Lit, premultiplied transparent smoky green alpha .10, queue 3000, cull back, ZWrite off and disabled ShadowCaster/DepthOnly. The table retains its existing room collision volume in runtime (the FBX itself defines neither colliders nor animation/scripts), and the glass geometry is separately identifiable.

## Dimensions / verification

- Exact original evaluated AABB `[-.590,-.290,0]..[.590,.290,.4515]` m (legacy Blender Z-up, +Y front), measured after FBX reimport. The pane upper surface is flat at **.4515 m**, keeping mug and diary/album/camera group placement at .451 m. The existing original AABB and BoxCollider are unchanged, no additional collision.
- 8,044 opaque frame triangles + 284 glass triangles, 8,328 total; both meshes are manifold after weld; no zero-area faces, UV coordinates finite and in [0,1].
- Test uses 25 real BVH raycasts across existing top-contact region: exact .4515 top and no opaque wooden slab immediately underneath the glass. The only underlying broad surface is original-height shelf at .1875 m. No broad transparent renderer footprint because the existing grounding thresholds exclude it by elevated position and thickness.
- The three normal placements in photographs-wall, living-after and living-set are unchanged. Existing obstacle slot must be specifically opted into by the integration code; a general change of all obstacle slots is unnecessary.
- `render.py` provides matched before/after Blender lighting, scale and camera; preview emulates the single-sided premultiplied tinted alpha blend and backface culling, with restrained dielectric specularity rather than true glass/refraction that Unity URP Lit does not provide by default. Unity Play Mode is not claimed.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
