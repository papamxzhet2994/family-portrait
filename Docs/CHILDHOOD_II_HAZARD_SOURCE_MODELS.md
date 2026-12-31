# CHILDHOOD II — hazard source model revision V2

Eleven tactile original 3D replacements for the exact existing hazard-source names, not generic room dressing. Seven hazard categories retain their existing placement, footprint, collision and attack mechanics. The floor hazard has deliberately no source prop.

- Signal bundle: broken ceramic terminal box, visible cloth-bound leads and copper fork conductors.
- Rounded CRT: convex glass, Bakelite and walnut frame, original-shaped directional display, actual recessed service cavity and coil.
- Wonky armoire / tall pendulum cabinet: split crowns, loosened doors and broken joinery, exposed inner shelf, clock hands and pendulum.
- Wall mirror splinter: actual separated silver/blue glass panes, worn wooden frame and exposed back braces; no camera/planar reflection.
- Tin wind-up snail / split stuffed toy: imperfect worn surfaces, real openings, brass winding and seam, exposed stuffing and wire spring.
- Chair / nightstand: separated seat planks and broken wooden spindles; drawer cavity and sagging lower drawer, brass pulls.
- Receiver / sequence meter: recessed coil/valve openings, real grille/dials, loosened service plates and copper leads.

The approved existing hazard art cloning computes the exact source's raw AABB and uniform gameplay fit first. The replacement is normalized to [-.5,0,-.5]..[.5,1,.5] and mapped into that raw AABB; the CRT's existing 180° sizing rotation remains. All eleven variants preserve the original source envelope exactly, so no additional collision, path blocking, hit area or effect origin is introduced. Original copied renderers remain enabled if a resource fails validation. The special mesh names **Convex cold glass**, **Mirror sliver**, **Spiral**, **Split seam** remain unique active renderers for the existing visual anchors. No new lights, scripts on prefab, colliders, health, root movement or music/audio changes.

## Reproduce / verify

- SourceAssets contains authoring Blender scene, FBXs, builder and exact normalized Unity mesh streams. Texture maps are imported from ChildhoodIIHazardModels resources. The generated FBXs are archival source; no accidental FBX axis/unit transforms in the runtime path.
- Unity execute method `FamilyPortrait.Editor.HazardModelNativeBaker.Bake`. Creates 15 mesh assets, 17 URP Lit materials and 11 prefabs, plus their .meta files. Each mesh validates its SHA256 and vertex/triangle/material slot data before import. Shared materials use authored 384px base color/normal maps.
- EditMode `FamilyPortrait.Tests.ChildhoodIIHazardModelTests`, all eleven exact source mapping and bound comparisons using the authored room prefabs (including shaped templates), plus missing-source fallback.
- Actual live camera evidence mandatory: run the existing hazard room PlayMode capture pipeline after integrating the approved effects and verify models at warning/attack/spent phases with camera pitch 52°. Blender preview is model-only, not an actual Unity room.
- Runtime art/baker/test Roslyn compile check used the project assemblies. No Unity launch or original checkout edits were made by the model author.
