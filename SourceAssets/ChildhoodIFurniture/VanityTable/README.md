# VanityTable — CHILDHOOD I
Original carved vanity furniture model for the apartment. One mesh and one opaque URP Lit material atlas: figured aged wood, darker structural walnut, tarnished cast brass, silvered mirror. The mirror uses metallic/smoothness physically rather than a painted reflection; no dynamic planar reflection camera is added. Profiled slab, sculpted cabriole legs, routed single drawer, open-pull handle, shaped mirror arch preserve the original object identity and overall silhouette.

## Reproduce
From repository root, with Blender 4.3 and Python 3 + Pillow/NumPy:
```sh
out=Assets/_Game/Resources/ChildhoodIFurniture/VanityTable
python SourceAssets/ChildhoodIFurniture/VanityTable/paint.py "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/VanityTable/make.py -- "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/VanityTable/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-vanity-proof
```

## Compatibility/verification
The source FBX is Z-up in Blender with its drawer facing +Y. Original evaluated bounds are (-.505, -.235, 0) to (.505, .2792813, 1.43) meters. Reimported result agrees within 0.00000013 m. It retains a flat tabletop at .785 m, checked at 30 rays in both coordinate signs around all three prop anchors. 6,190 triangles, 18,570 UV loops, all in [0,1], and no degenerate triangles (minimum area 1.22e-6 m²). Serialized original FBX placements: keepsake-room and sonya-window, both wall group furniture with original active nontrigger collider. The first-floor runtime replacement logic, colliders, interactions and room prefab data are left unchanged by these asset files.

The verification script renders identical lighting and elevated camera from the original and new actual FBX. Native Unity play mode has not been run as part of this asset authoring check; in-room reflections depend on the existing Unity environment lighting.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
