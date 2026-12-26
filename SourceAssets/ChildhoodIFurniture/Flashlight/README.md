# CHILDHOOD I: Household flashlight

A domestic faded red anodized metal flashlight, with real stepped machined grip, removable battery cap, black mechanical slide switch, flared head matching original +Y tilted optical pose, a separate polished parabolic reflector, non-emissive central bulb, and optically recessed clear protective glass. Separate transparent URP material (using existing transparent GlassCoffeeTable settings, lower alpha and high smoothness); no Light or emission added. Existing placement/behavior/colliders unchanged.

Exact legacy Blender AABB (-.043,-.1111268028617,.0022728983313)..(.043,.1281980872154,.0810338556767). Legacy tilt and base contact reproduced. Eight serialized instances: six bedside cabinet Surface (-.91,.719,1.01), yaw 80°, in wardrobes/gift-room/sonya-stacks/playroom-rabbit/sonya-window/playroom-truck, plus two floor variants in curse-faded-mirror/lost-corner. All m_AddedComponents=[]; original nearby cabinet object retains separate sibling Surface. No player item, weapon, gameplay or lighting change.

Rebuild and verify from repository root:
```sh
A="$PWD/Assets/_Game/Resources/ChildhoodIFurniture/Flashlight"
python SourceAssets/ChildhoodIFurniture/Flashlight/paint.py "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/Flashlight/make.py -- "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/Flashlight/verify.py -- "$A/Model.fbx"
```
Actual reimport: 8156 tris, 2 remapped URP materials, one normalized UV atlas, zero degenerate triangles/nonmanifold edges after 0.1 micrometer weld, seven underside contacts .002273–.003155 m and five optical ray tests with separate glass, reflector recessed 0.0231–0.0264 m. Unity runtime not executed.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
