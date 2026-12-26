# RotaryTelephone
Hand-authored red domestic Bakelite telephone, preserving the original Stage04 visual identity, original warm amber dial, and low static decorative placement. Rounded shoulder and case seam, continuous arched receiver with shaped paired ear/mouth cups and cradles, real ten-hole annular rotary fingerwheel with chamfered apertures, stationary printed number ring seen through the apertures, directory center paper and nickel mechanical finger stop. Continuous coiled cable connects the body and receiver; all parts fit within the old envelope. Original 1536×1024 albedo and metallic/smoothness atlas, one renderer/material.

Legacy: Stage04/Electronics/RotaryTelephone.fbx, Blender +Y front, Z up.
Reimported AABB min (-.153, -.1095, -.001), max (.1826095, .1095, .2055) m. Original broad supporting underside preserved to sub-micrometre tolerance at z=-.001. Actual geometry is static, not a new interactable object.

Serialized use count: six FBX instances, gift-room, playroom-rabbit, playroom-truck, sonya-stacks, sonya-window, wardrobes. All have empty added component lists and use existing surface slots. The runtime substitution must use explicitly approved legacy mesh-bounds fit rather than adding collisions. RoomDressing reserves RotaryTelephone in Sonya rooms before installation; FloorSession discovers the original named active transform and constructs ChildhoodTelephone with that anchor. Maintain the original root and name. The replacement child must not use that name. This preserves current distance checking (1.65 m), used checkpoint, audio and memory logic; no script or gameplay edit is contained in this asset patch.

Blender validation: 12,076-triangle manifold mesh after 1e-7 weld, finite UV in [0,1], all triangle areas positive, seven downward support references checked from below at z=-.001. Ten additional independent vertical rays traverse the actual fingerwheel holes to the stationary printed plate at z=.1465. Matched camera/lights use original Household atlas on the old FBX. Unity runtime check still required.

From repo root:
```sh
python SourceAssets/ChildhoodIFurniture/RotaryTelephone/paint.py Assets/_Game/Resources/ChildhoodIFurniture/RotaryTelephone
python SourceAssets/ChildhoodIFurniture/RotaryTelephone/import_metadata.py "$PWD"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/RotaryTelephone/make.py -- "$PWD/Assets/_Game/Resources/ChildhoodIFurniture/RotaryTelephone"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/RotaryTelephone/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-phone-proof
```

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
