# CHILDHOOD I: Angle desk lamp

A worn vintage adjustable metal lamp with pressed sage enamel weighted base and dark sole, small rocker switch, twin stamped links, metal pivot pins/washers, physical helical counterbalance springs and integrated cable. A shaped bell shade opens into a real hollow ivory reflector containing a separate ceramic socket and matte bulb; no false closure disc. This is a render-only model with no added light or emission, preserving the original separate room light and its color, range and placement. Original +Y-front Z-up pose, legacy shade axis and exact AABB (-.146,-.146,0)..(.146,.161307737,.473461539). Existing two placements (sonya-stacks and sonya-window) nest under the same workplace surface (-.54,.795,-.03), no model-local added components. The existing editor composition `Lamp("AngleDeskLamp", -.54f, -.03f, .795f, 1.29f, "FFC998", 1.85f, 3.5f, g)` remains untouched.

Rebuild and verify from repository root:
```sh
A="$PWD/Assets/_Game/Resources/ChildhoodIFurniture/AngleDeskLamp"
python SourceAssets/ChildhoodIFurniture/AngleDeskLamp/paint.py "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/AngleDeskLamp/make.py -- "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/AngleDeskLamp/verify.py -- "$A/Model.fbx"
```
Actual reimport: 11280 tris, one normalized UV atlas/material, 0 zero-area triangles, 0 nonmanifold edges after 0.1 micrometer weld, 9 exact flat base ray contacts and five rays entering the legacy shade mouth to hit bulb/inner reflector. Unity runtime not executed.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
