# EnamelKettle
Hand-authored vintage domestic stove kettle, retaining original warm cream enamel body, sage green lid, black ebonite handle and warm aged mouth rim. Spun hollow vessel and gently sculpted curved shoulder, true separate convex lid and mushroom knob, exposed rolled neck and rim, broad heat-darkened foot, continuous curved hollow spout with tapered elliptical sweep and rolled outlet, separate curved dark-metal bail and soft raised grip with physical pivot brackets and rivets. One restrained faded botanical transfer is integrated into the original enamel atlas, no extra decal mesh or clutter.

Legacy: Stage04/Household/EnamelKettle.fbx, Blender +Y front, negative-X spout, Z up.
Reimported AABB min (-.24486148, -.148, ~0), max (.148, .148, .32825103) m, identical to legacy within 3.0e-8 m. Original broad supporting bottom preserved: seven independent contact rays from below confirm z≈0 within 4e-8 m. Central outlet ray travels .177 m before hitting an internal wall, confirming a genuinely open spout rather than a painted dark cap. One mesh/material, 11,720 triangles and original 2048×1024 albedo and metallic/smoothness atlas, one URP material. Welded after 1e-7 merge: no open/nonmanifold edges; min triangle area 3.75916e-7 m²; finite UV in [0,1].

Serialized use count: two exact legacy FBX instances, exchange 1/living-after 1. Both are kind:3 Surface one-choice placements at table-after-guests group, empty added component lists and no colliders or kettle interaction. Preserve the seed choice, original root name and transform; explicitly approved legacy mesh-bounds fit rather than adding collisions. This is purely visual furniture dressing; no runtime/prefab or gameplay edits included. Actual tabletop integration identified 18 new triangle overlaps with the separately authored SoupPot. The lower positive-X sector was relieved locally by 4–5 mm (inner and outer enamel skins move together), with the original exact maximum retained at z=.019 where the pot is safely tapered. The exact serialized exchange/living-after transforms now produce 0 pairwise BVH overlaps in each room, matching the original pair.

Matched Blender camera and lights use the actual original Household atlas on the old FBX and authored material on the new imported FBX. Unity rendering still needs native verification.

From repo root:
```sh
python SourceAssets/ChildhoodIFurniture/EnamelKettle/paint.py Assets/_Game/Resources/ChildhoodIFurniture/EnamelKettle
python SourceAssets/ChildhoodIFurniture/EnamelKettle/import_metadata.py "$PWD"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/EnamelKettle/make.py -- "$PWD/Assets/_Game/Resources/ChildhoodIFurniture/EnamelKettle"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/EnamelKettle/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-kettle-proof
```

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
