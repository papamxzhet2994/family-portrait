# Approved expansion art (batch A)

Visual-only replacement of uncontrolled_anger, inner_demons, screaming_mirror.
All three user-approved static originals are exactly preserved, with packed
Blender source, author scripts, original exported FBX and 20 base-color textures. Inner demons uses a
triangle-only transport FBX to prevent Unity discarding authored n-gons. The
original is also preserved under SourceAssets; see triangulation_audit.json and
triangulate_approved_fbx.py. All 9,806 oriented material triangles match, UVs
exactly match, max corner position drift is <0.1 micrometer, and custom normal
encoding changes at most 0.13 degrees. No authored design change.
Independent FBX roundtrip yielded 3076 / 9806 / 4228 triangles, 6 / 7 / 7
material slots, valid UVs and zero degenerate triangles at a 1e-10 area threshold.
The per-material signed authored bounds in the baker catch an incorrectly
reflected or rotated import (e.g. violet mask on the wrong side). The importer
keeps vertex normals/UVs and corrects reflected winding/tangent handedness.

## Native bake
Use Unity 6000.3.19f1 batch execute method
FamilyPortrait.Editor.ExpansionItemNativeBaker.Bake.
It generates 3 native meshes, 20 URP materials and 3 visual-only prefab
resources scoped to ChildhoodII resources (full campaign, excluded from demo).
The generated prefabs contain only MeshFilter/MeshRenderer and unit local
TRS. They preserve original no-caster/no-receiver shadow policy. Material base
colors, metalness and roughness are the approved Blender manifest values;
roughness becomes 1 - smoothness. No extra light, collider, audio or reflection
camera. No runtime mesh transformations or per-instance material allocations.

## Runtime scope
Only the exact approved three model IDs dispatch to the new prefab; missing
resource falls through to the original procedural art. The legacy software
icon still uses original ItemMesh and PaintIcon, unchanged. No item balance,
IDs, drop table, catalogue policy, pickup motion, shop selection, save or
combat logic changes. These are all tier-II passives, not standard merchant
active stocks. The paid Breakdown room Outbursts offers include
uncontrolled_anger; Screaming Mirror's combat clone retains the exact 0.61
scale and offset with the same model dispatch.

## Verification to run after bake
- EditMode FamilyPortrait.Tests.ExpansionItemNativeArtTests: exact native mesh,
  geometry/slot/texture/material/axis/identity/negative scope and old icons.
- PlayMode FamilyPortrait.Tests.CheckpointTransactionsPlayModeTests:
    ChildhoodIIApprovedExpansionItemsUseRealPickupModelsAndMirrorPose
    ChildhoodIIBreakdownApprovedAngerTakesFourCoinsAndPersists
    OrdinaryShopCannotOfferApprovedPassivesAsActives
- Existing ExpansionItemCatalogTests, ExpansionRunIntegrationTests and
  ShopSpendsCoinsOnceAndKeepsThePurchaseOnContinue: regressions.
- Optional environment FP_APPROVED_EXPANSION_ITEM_CAPTURE_DIR enables actual
  Unity camera PNGs for all three pickups, combat mirror pose and paid anger.
  The pickup fixture instantiates real catalog templates in a real
  second-floor campaign; not a seeded drop selection. The Breakdown case
  forces three competing offers owned only within the isolated test profile,
  then uses the actual campaign purchase/Continue path. The ordinary merchant
  exclusion is intentional rather than injecting passives into its stocks.

The independent Blender FBX audit is in SourceAssets/Items/ExpansionItemModels/
fbx_reference.json. Native Unity bake and tests are intentionally pending until
the isolated owner testing stage is available. Do not equate this preparation
with native runtime verification.
## Native validation, 2026-12-31
Unity 6000.3.19f1 imported both bundles; all 8 focused EditMode tests passed (including 4 summon tests). Combined PlayMode: 24/25 passed on the first run; the lone pickup test was sampling an in-progress camera transition. After waiting for the real 52-degree camera, it passed. A final pickup-only visual adjustment starts the existing spin at the readable face of the approved masks and mirror (no combat change, no fallback change); all 3 focused PlayMode pickup, paid Breakdown and shop stock regressions passed. Actual camera frames captured at 52 degrees. The 2 summon PlayMode tests passed together with 20 catalog and expansion integration regressions; no changes to attack logic.
