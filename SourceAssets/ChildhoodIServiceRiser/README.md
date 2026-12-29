# Childhood I service riser (playroom-rabbit pilot)

The reported dark "column" was the procedural service riser in RoomRelief.Bay; its old seven slats and rails show up in the screenshot beneath the Doll street prefab in the playroom-rabbit (Iris wallpaper and MutedMosaic). It had no collision and lived inside combined visual-only Room relief.

The replacement is an original worn sage-painted sheet steel casing, rounded housing, separate panels with metal screws, recessed louvres and grounded plinth. Model: one renderer, one URP material, 7108 tris and two 1024² atlases; Blender FBX reimport confirms 0 degenerate triangles, 0 invalid UVs. Preview renders are Blender-only, not Unity.

## Integrating after approval
1. Apply service-riser.patch (code-only diff checked against checkout) to the target checkout.
2. Copy the new test plus .meta from Patch/Assets/_Game/Tests/EditMode.
3. Copy ChildhoodIServiceRiser folder and its sibling .meta into Assets/_Game/Resources.
4. Copy Source into SourceAssets/ChildhoodIServiceRiser.
5. Run ChildhoodIServiceRiserTests and RoomReliefGeometryTests, then actual playroom-rabbit Play Mode capture and door-route traversal on rectangular + shaped rooms.

The visual-only prototype is intentionally scoped to the exact playroom-rabbit id. It replaces only the former service box; all other relief and lighting objects remain. In the 16x12 room it sits at (-1.68,0,5.6325), same as original footprint. The optional group contains the visual and three EnvironmentSolid colliders (plinth, shaft, vent). Existing route/reward/cutout checks are applied after DressFloor; a failed check disables the entire service box only, never any light or the RoomLightRig. Other rooms and floors retain the old combined geometry. Blender (+X width, +Y front, +Z up) exports Y-up Unity model with native orientation. Unity test has been written, but not run here.
