# CHILDHOOD I: Open diary

An old open oxblood clothbound diary, with individually curved leaf geometry, uneven page edges, spine crease, paper block and actual hexagonal wooden pencil with sharpened wood and graphite tip. The original drawing of three colored child stick figures and ground line is retained exactly (LegacyDrawing.png is the original 109×109 source crop out of the existing Household.png, legacy UV rectangle U=.2587890625..365234375, V=.3837890625..490234375, source pixel bounds 265,522–374,631); no new narrative or handwriting is invented. Other page remains blank except subtle ruled lines and wear. Exact original Blender +Y-front Z-up AABB (-.1765,-.117,0)..(.1765,.117,.05599863827228546). Pencil lies along original diagonal centerline from (-.079,-.037,.050) to (.134,.060,.045), with measured contact offsets. Existing placement and behavior unchanged.

Actual serialized instances: hall-clock/hall-shoes/televisions-single/televisions-twins bench Surface (-.2,.471,-.015); keepsake-room/sonya-stacks/sonya-window study Surface (.25,.953,-.03); living-after/living-set/photographs-wall Surface (-.42,.451,-.62); curse-faded-mirror/lost-corner special Flashlight floor alternative (-5.17,0,-4.27). No added components in any legacy diary instance; integration whitelist can exclude special slots.

Rebuild and verify from repository root:
```sh
A="$PWD/Assets/_Game/Resources/ChildhoodIFurniture/OpenDiary"
python SourceAssets/ChildhoodIFurniture/OpenDiary/paint.py "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/OpenDiary/make.py -- "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/OpenDiary/verify.py -- "$A/Model.fbx"
```
Actual reimport: 7480 tris, one normalized UV atlas/material, 0 zero-area triangles, 0 nonmanifold edges after 0.1 micrometer weld, 12 flat base ray contacts, 9 pencil/page contact samples with less than 0.5mm paper seating and natural spanning of gutter. Unity runtime not executed.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
