# EnamelMug — CHILDHOOD I
Original warm cream enameled steel cup, matching familiar Soviet/early-2000s household proportions. A genuine closed-boundary hollow shell flows through the flat supporting underside, thin outer wall, rolled dark blue-grey lip, inner wall and recessed interior base. Separate continuous molded steel strap follows the old handle's left-side envelope, with a large real opening. Warm glazed enamel fades naturally into worn tea-colored interior, sparse chips reveal actual metallic-map steel rather than painted brown stains. One mesh renderer and explicit URP Lit material, author-created albedo and packed metallic/smoothness atlas, no imported assets. No runtime changes.

From repository root:

```sh
python SourceAssets/ChildhoodIFurniture/EnamelMug/paint.py
blender -b -P SourceAssets/ChildhoodIFurniture/EnamelMug/make.py
python SourceAssets/ChildhoodIFurniture/EnamelMug/metadata.py
blender -b -P SourceAssets/ChildhoodIFurniture/EnamelMug/verify.py
```

Matched before/after `render.py` imports the actual legacy/new FBX with identical Blender camera and lighting. Native Unity run not performed.

Audit:
- 5,272 triangles, two closed manifold welded components, one non-degenerate UV atlas; exact old global X [-.10136236,.053] m, Y ±.053 m, Z [0,.10133537] m.
- Five base raycasts hit original zero support plane, five vertical mouth rays reach recessed cavity floor (.0065 m) rather than fake lid, five clear side rays through the handle hole and three actual strap boundary hits. Inner wall normals face into the cavity and floor normal faces up.
- Interior UV sampling at actual FBX ray hits confirms the darker aged lower glaze brightens toward the lip.
- Legacy GUID 590e5618817348a3bfc6d184d0b1e6c7 used in 8 nonboss Surface instances: photo-event (1), keepsake-room (1), exchange (1), living-after (2), photographs-wall (2), living-set (1). Existing support heights .451, .753, .79 m in theme/layer compositions, yaw and placements unchanged.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
