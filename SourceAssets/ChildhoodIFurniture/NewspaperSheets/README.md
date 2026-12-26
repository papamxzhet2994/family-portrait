# CHILDHOOD I: Newspaper sheets

Three overlapping thin creased sheets of aged newsprint, with realistic cross-folds, lifted free corners, slight edge irregularities and original generic newspaper typography. Replaces old raised fake text bars with printed content: generic section headers, miniature abstract line marks, and generated non-specific halftone rooflines; no real article, identifiable place, names or plot details are added. Exact original three XY rectangles, ordering, footprint and pivot retained; former raised text peak becomes natural lifted paper corner. Legacy Blender AABB (-.258500010,-.2315,.0028489847)..(.323500007,.1645,.044500023).

30 serialized legacy instances across 18 room templates, all floor props with no model-local added components. Three boss arena instances (dinner/no-signal/mr-cuddles), one challenge-rehearsal, four special curse-faded-mirror/lost-corner (2 each), remaining 22 ordinary. Some are variants under CassetteRecorder or nearby storage compositions; integration must preserve those choices and existing whitelist exclusions.

Rebuild and verify from repository root:
```sh
A="$PWD/Assets/_Game/Resources/ChildhoodIFurniture/NewspaperSheets"
python SourceAssets/ChildhoodIFurniture/NewspaperSheets/paint.py "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/NewspaperSheets/make.py -- "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/NewspaperSheets/verify.py -- "$A/Model.fbx"
```
Actual reimport: 4776 tris, 3 separate closed thin-sheet components, one normalized UV atlas/material, 0 zero-area triangles, 0 nonmanifold edges after 0.1 micrometer weld, 27 thickness ray samples 0.000387–0.000542 m and 2450 dense overlap samples, minimum positive gap 0.000252 m. Unity runtime not executed.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
