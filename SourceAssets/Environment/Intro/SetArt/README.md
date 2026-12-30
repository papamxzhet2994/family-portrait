# Family album intro static art draft
Based on HEAD b7b8dca1 (latest Codex acting), approved glass correction in QA, and existing approved models.
Stage is isolated. Tested in SchoolCheck native Play Mode; no user checkout/main modifications.
- The runtime backlot's sideboard at (.98,0,2.45) is replaced by the approved
  DrawerChest, fitted to .68 x .952 x .45 m. The existing top remains y=.952,
  precisely under the album's pickup rest at y=.959. No album animation changed.
- Memory's short shelving at (-1.96,0,-1.30) has approved KenneyLowBookcase
  fitted over the old union bounds, rotated to face into the room (+X).
  Existing crayon block visuals are replaced with already-authored books.
- The photograph backlot's toy dump truck is replaced by approved ToyDumpTruck
  in the same union bounds, front +X, no change to separately scattered blocks.
  Childhood hands are posed to the scattered blocks at z=.261 relative to first
  backlot; truck minimum world-relative z=.2815, so no direct hand target moves.
- Dinner utensils are real separate fork/spoon models, replacing the six visible full DiningCloseup Fork/Knife meshes; obsolete primitive heads remain disabled. Fitted after any existing
  setting adjustment. No animated object, actor, light, camera or collision moved.
  Source meshes remain enabled if resource missing, invalid or pair not safe.
  Cutlery bottom seats exactly +0.0004m over its visible native tabletop support. Restore callback reenables only old visible utensil renderers on film destruction.

Copy new SetArt/ directory + .meta, IntroAlbumSetArt.cs + .meta, IntroSetArtPlayModeTests.cs + .meta, and ONLY the three new cached Print PNGs over their existing assets. Apply
the call-site changes (including editor-only photo observer/cache bypass) in AlbumCutSet.cs and the three-line changes
in IntroAlbumFilm.cs onto current integration versions; do not overwrite
concurrent edits. Existing approved gameplay resources need no copies.
Source/make_set_art.py builds both FBXs and maps and produces comparison
renders. Source/verify.py validates fresh reimports: DinnerFork 840 tris,
TeaSpoon 1112 tris, one mesh/material each; valid finite normalized UVs
and no zero-area triangles. Albedo + metallic/smoothness atlas 512x512.

The PNGs are actual Blender renderings of before/after model-layout proxies
from code, not exact Unity frame captures. Legacy materials, existing refined
cutlery handles and characters are not reconstructed in these proxies.
Native QA should assert exactly one replacement under the runtime sideboard,
the shelf and truck; count fitted cutlery after the existing position shifts,
confirm all original actor/prop transforms remain identical, check sideboard
top and photo hand clearances, then capture actual Unity frames.

Native QA: result6.xml Passed, six utensils grounded and no glass collision,
cabinet y=.952 support and album pickup/reverse seek, exact old shelf/truck
envelopes, rug wheel contact and unchanged child wrist clearance. The photo
backlot is baked and destroyed; tests inspect the stage via an editor-only
observer. In normal release the three updated PNGs still load from cache.
The temporary original static-child rig bake was removed; verified modern
AlbumRig SHA256 6D6D3ADE20B09FEB15344018793F4E940CCB487837B209E05DE88DB6FD1F002D
unchanged. School.png SHA unchanged. Native legacy-pose rebakes Sonya, Truck,
Builders match the prior child composition; every-other-pixel comparison
outside truck region >20 RGB difference only 0, 27, 2 respectively.
Actual 960x540 Unity frames: SchoolCheck/dot-intro-set-art-capture-legacy.

Reproduction from repository root (Blender 5.2):
blender -b -t 1 --python SourceAssets/Environment/Intro/SetArt/make_set_art.py -- . Builds/FP_IntroSetArt_Regenerate
blender -b -t 1 --python SourceAssets/Environment/Intro/SetArt/verify.py -- Builds/FP_IntroSetArt_Regenerate/Assets/_Game/Resources/FamilyAlbumCut/SetArt
The generator writes an isolated review tree. Keep the existing Unity material and metadata GUIDs;
copy only generated FBX/PNG assets after verification. The existing shader metadata stays in the repo.
Normal release always loads the four cached photographs. The editor-only observer in the native
fixture can force a backlot bake for validation, not for shipping; the approved album prints
were baked using the c290159a static-child pose solver in temporary QA code, then removed.
No current character rig, child skin, animation or camera changes are needed for the static set pass.