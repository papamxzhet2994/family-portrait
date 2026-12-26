# CHILDHOOD I: Enamel soup pot

A domestic enamel cooking pot with a true hollow pressed steel body and rounded lower shoulder, cream enamel and navy rolled rim, separate domed blue enamel lid, turned black Bakelite knob and nickel washer, and two continuous formed metal loop handles with real finger openings and welded oval mounting lugs. Small irregular enamel chips expose underlying steel and have matched metallic/smoothness response. No loose clutter. Exact original Blender +Y-front Z-up AABB (-.21556931734,-.163,0)..(.21556931734,.163,.258). Existing placement and any parent collider unmodified.

Rebuild and verify from repository root:
```sh
A="$PWD/Assets/_Game/Resources/ChildhoodIFurniture/SoupPot"
python SourceAssets/ChildhoodIFurniture/SoupPot/paint.py "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/SoupPot/make.py -- "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/SoupPot/verify.py -- "$A/Model.fbx"
```
Actual reimport: 10748 tris, one normalized UV atlas/material, 0 zero-area triangles, 0 nonmanifold edges after 0.1 micrometer weld, 9 exact flat base ray contacts, 6 unobstructed handle-opening rays, lid knob maximum height .258 m. Unity runtime not executed.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
