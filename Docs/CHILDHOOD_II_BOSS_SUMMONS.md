# CHILDHOOD II — articulated boss summons

User approved the exact PuppetSummon V3 (13,172 triangles) and GuestHand (5,008 triangles) on 31 December 2026.

- Both replacement variants use the original five renderer nodes at the same four moving joint pivots and pooled host. The pose clock, Euler rotations, heading, reveal scale, hide threshold, position and every attack/damage/reward method are unchanged.
- Textured opaque URP Lit surfaces are used while fully revealed. The existing discrete 48-step dissolve selects shared lit transparent materials only during fading; the original scale .62–1 and hide threshold .999 are unchanged. Base and fade share authored texture maps. No new lights, colliders, health, rigidbodies, or shadow casters.
- All ten meshes, 12 base + 12 normal maps and the original source are exclusive to Childhood II. Any missing/invalid variant bundle falls back to the original procedural silhouette before creating a single part.
- Native render meshes are generated from the exact reimported, user-approved FBX vertex data, avoiding raw FBX .01/100 or axis errors. SourceAssets includes FBX, packed Blender scene, original generator/audits, reproducible export_native.py and the generated per-part binaries. Each joint's coordinates are in meters at its original pivot. All 10 parts closed manifold in Blender; geometry, slot order, tangents/UV and normal data are preserved (smooth shading where originally authored).
- Materials reproduce original roughness/normal strength, use imported NormalMap type and sRGB albedo, mipmaps, no texture variants per summon. Shared meshes/materials are never destroyed by pooled objects.

## Native import / verification
Run Unity 6000.3.19f1 batch execute method `FamilyPortrait.Editor.BossSummonNativeBaker.Bake` (clean warmed verification checkout preferred), then verify the reported meshes and generated 10 .asset + 24 .mat files and their .meta files. Do not copy raw FBX geometry directly into runtime renderer.
- EditMode: `FamilyPortrait.Tests.ChildhoodIIBossSummonNativeTests` (four cases across both variants: exact mesh/material/pivots, rotations and position, reveal and shared asset retention; missing-resource atomic fallback).
- PlayMode: `FamilyPortrait.Tests.ChildhoodIIBossPlayModeTests.SummonUsesTwoArticulatedModelsAndDefeatClearsThem` original regression.
- PlayMode real room: `FamilyPortrait.Tests.ChildhoodIIBossSummonRoomTests.ApprovedModelsAppearDuringRealBossSummonsThenClearOnVictory`. Set `FP_CH2_SUMMON_CAPTURE_DIR` to collect real game-camera frames with both attacks during both bosses. Seed search chooses actual boss ContentSeed and attack wheel offset, no artificial attack injection. Player survival allowance is test-only. Verify 52° camera, live native resources and cleanup on victory.
- Offline compile of both runtime scripts, baker, EditMode and PlayMode test (with existing helpers) passed using the project's own Unity Roslyn C#9 assemblies. Native Unity run and camera inspection are mandatory before publication.
