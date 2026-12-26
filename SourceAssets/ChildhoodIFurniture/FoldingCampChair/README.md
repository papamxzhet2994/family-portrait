# Folding camp chair / CHILDHOOD I
A new original, worn brown tubular-frame folding household chair with olive canvas, two scissor frames, hardware pins and washers, genuine cross braces and under-seat tabs, floor ferrules, suspended canvas sag, rolled bindings and handmade stitched hems. The vintage color family, thin silhouette and forward direction follow the existing chair. No external model or artwork.

From the repository root:
- `python SourceAssets/ChildhoodIFurniture/FoldingCampChair/make_texture.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/FoldingCampChair/make_chair.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/FoldingCampChair/audit_chair.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/FoldingCampChair/render_comparison.py -- before /tmp/fp-folding-before.png` (and equivalent after command)
- `python SourceAssets/ChildhoodIFurniture/FoldingCampChair/make_metadata.py` reproduces stable Unity material and importer metadata using the existing desk-chair templates.

One static mesh with 9,640 triangles, two explicit URP material remaps, sharing authored 1024px albedo and tangent-space normal PNG. Blender front is +Y, exported standard FBX -Z forward/Y up. Actual reimport verified no degenerate triangles, 28,920 finite UV corners, zero open/nonmanifold edges after 0.1µm weld, all four feet within .18mm of the original minimum, legacy AABB match within 6e-8m. Original seat flat surface is .455m; new seat's shallow fabric sag is intentional (.439–.447m at center/test points). Mesh/collider outer extents retained exactly.

Seven serialized instances are confined to five first-floor room prefabs: challenge-rehearsal (3), exchange, hall-clock, living-after and televisions-twins (one each). No arena instances. Existing layer, room transform, active solid BoxCollider and orientation remain untouched; runtime art swap is handled separately. Native Unity play mode has not been run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
