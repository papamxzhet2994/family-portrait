# TinToyRobot
Hand-authored vintage tin wind-up toy, retaining the original mint torso, brown head, red eyes, blue boots, dark limbs and copper pincers. Smooth pressed tin shapes with rolled hems and paint wear, finite molded seams, knee/shoulder/elbow joints, actual two-piece open grippers, convex non-emissive red lens eyes, chest dial and stamped louver slots, and genuine paired hollow oval wind-up key loops folded flat against the rear plate. The folded key stays within the former slim rear envelope. Static decorative toy, not a new enemy or pickup.

Legacy: Stage04/Toys/TinToyRobot.fbx, Blender +Y front, Z up.
Reimported AABB min (-.184124365, -.0495, ~0), max (.184502795, .082, .3795) m, equal to legacy within 3.4e-8 m. Original boot positions and flat support remain; 10 independent contact rays through both soles confirm z≈0. 11,420 triangles, one mesh/material, 2048×1024 original albedo and metallic/smoothness atlas, one URP material. Welded after 1e-7 merge: 5864 vertices/17130 edges, no open/nonmanifold edges; min triangle area 9.232e-9 m²; finite UV in [0,1].

Serialized use count: 12 exact FBX instances, gift-room 2, playroom-rabbit 4, playroom-truck 3, toys-corner 3. All added component lists are empty. Old surface/floor variants and active root name must remain intact; use specifically allowed legacy mesh-bounds fit rather than adding collisions. RoomDressing.HideOpenedToyTrunkLidDressing currently includes TinToyRobot and disables all child Renderers only in the associated closed chest lid surface slot. The inert replacement child obeys that existing behavior; do not rename, move or replace the original root. No script, collider, enemy or gameplay edits included.

Matched Blender camera and lights use the original Household atlas on the old FBX; new FBX reimport and actual material applied. Unity gameplay visual verification remains required.

From repo root:
```sh
python SourceAssets/ChildhoodIFurniture/TinToyRobot/paint.py Assets/_Game/Resources/ChildhoodIFurniture/TinToyRobot
python SourceAssets/ChildhoodIFurniture/TinToyRobot/import_metadata.py "$PWD"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/TinToyRobot/make.py -- "$PWD/Assets/_Game/Resources/ChildhoodIFurniture/TinToyRobot"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/TinToyRobot/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-robot-proof
```

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
