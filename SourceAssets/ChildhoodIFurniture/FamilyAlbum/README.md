# Family photograph album / CHILDHOOD I
Original worn fabric-bound closed album and matching opened alternate. Rounded cloth boards, rolled spine with pressed seam and restrained thread stitching, warm paper block with real individually layered signatures, slightly warped paper, physical corner mounts, separately raised original photographs and faded caption strips. The cover retains the childhood four-person family motif via the already approved `Assets/_Game/Resources/RewardModels/family_portrait/FamilyPrint.png`, used in the existing wall-calendar rework and reward. The opened variant retains the exact original legacy FamilyA and FamilyB compositions from `Assets/_Game/Art/Environment/Childhood/Textures/Household.png`, in their original positions and order (FamilyA viewer-left, FamilyB viewer-right). No new family artwork, no invented text or memory, no alteration of OldBirthdayPrint.png.

Original `OldPhotoAlbum` behavior: forced selection in album room via RoomDressing; nearby interaction calls `RestoreRead()` and `RoomPropView.ShowAlternate(original,"FamilyAlbumOpen")`; memory old-birthday-page, HUD image OldBirthdayPrint, progress/read save all unchanged. Parent integration may opt in to the new `ChildhoodIFurniture/FamilyAlbum/Open.fbx` alternate only for existing first-floor art holders (preserve legacy fallback elsewhere), matching original alternate bounds/pivot exactly. Existing legacy FamilyAlbumOpen.fbx not edited by this asset patch.

From repo root:
- `python SourceAssets/ChildhoodIFurniture/FamilyAlbum/make_texture.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/FamilyAlbum/make_album.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/FamilyAlbum/audit_album.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/FamilyAlbum/render_comparison.py -- before /tmp/fp-album-before.png` (and equivalent after, before-open, after-open).
- `python SourceAssets/ChildhoodIFurniture/FamilyAlbum/make_metadata.py` reproduces stable Unity metadata and material remaps from the existing templates.

Two static meshes closed/open with 3,000/8,168 triangles and 9,000/24,504 finite valid UV corners; one explicit URP fabric/paper material shared by both, 1024x1024 authored albedo and grain normal. Reimport of actual old/new closed and alternate FBXs verified exact evaluated envelopes within 2.08e-8/2.23e-8m respectively, no degenerate triangles (minimum area 1.98e-7/2.42e-7m²), no open/nonmanifold edges after 0.1µm weld. Five bottom-support probes match original closed Z=-.0010800m and open Z=.00049998m. Raised open photo rays .0552618/.0560884m, unmounted page surfaces .05225–.05291m, gutter .03413m. Original root offset Y=.0010800138m preserved.

Eleven serialized ordinary references: gift-room 1, keepsake-room 2, living-after 1, living-set 1, photo-event 2, photographs-wall 4. Five dresser slots at (-.23,.953,-.09), three dining table slots (-.48,.753,-.08), three living room low table slots (-.42,.451,-.62) (alternative selection group). Three arena refs (dinner-arena, mr-cuddles-arena, no-signal-arena) excluded by runtime integration. Existing art root, slots and gameplay unchanged; no new collider, animation or scripts. Native Unity play mode has not been run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
