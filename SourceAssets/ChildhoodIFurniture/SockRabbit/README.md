# CHILDHOOD I: Handmade sock rabbit

A loved handmade toy rabbit sewn from faded sage knit and brown sock fabric, preserving the original head/ear/arm and torso/paw color grouping, seated silhouette and brick-red nose. Stuffed hand-tuned body/limb profiles, asymmetric curved floppy ears with inset sewn lining, mismatched button eyes with cotton thread, small embroidered mouth, visible torso seam and one modest pieced repair. No extra props, no enemy or boss change. Exact original Blender +Y-front Z-up AABB (-.144,-.086546123,.005)..(.144,.119755834,.495575279). Both feet preserve original .005 floor support. Actual authored instances are toys-corner and playroom-rabbit, both nested in the floor composition beside the toy trunk (-.52,.025,-.57), yaw 21°, no added components. OpenSeamRabbit is a distinct asset and remains untouched.

Rebuild and verify from repository root:
```sh
A="$PWD/Assets/_Game/Resources/ChildhoodIFurniture/SockRabbit"
python SourceAssets/ChildhoodIFurniture/SockRabbit/paint.py "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/SockRabbit/make.py -- "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/SockRabbit/verify.py -- "$A/Model.fbx"
```
Actual reimport: 6300 triangles, one normalized UV atlas/material, 0 zero-area triangles, 0 nonmanifold edges after 0.1 micrometer weld, six exact padded foot base ray contacts. Unity runtime not executed.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
