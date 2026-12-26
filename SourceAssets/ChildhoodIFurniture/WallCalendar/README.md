# Wall calendar / CHILDHOOD I
Original vintage cardboard-backed household wall calendar with three thin individually shaped paper leaves, gently curled lower corner, folded binding staples, actual wire hanging loop and pin. The old calendar used the legacy pixel-art four-person FamilyB family tile and an undated 4×7 grid with blank extruded squares; this design preserves the childhood-family motif via the project's existing approved portrait print at `Assets/_Game/Resources/RewardModels/family_portrait/FamilyPrint.png`, retaining all four figures and not creating or substituting other faces. Correct Cyrillic typography and conventional 28-day February Monday-first grid replaces the rectangles. No year or story chronology is invented (the original had none). Saturday and Sunday numbers are muted red. The typography is part of the original paper albedo, not protruding blocks. No external model or artwork.

From repo root:
- `python SourceAssets/ChildhoodIFurniture/WallCalendar/make_texture.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/WallCalendar/make_calendar.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/WallCalendar/audit_calendar.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/WallCalendar/render_comparison.py -- before /tmp/fp-calendar-before.png` (and equivalent after command).
- `python SourceAssets/ChildhoodIFurniture/WallCalendar/make_metadata.py` reproduces stable Unity metadata and material remaps from the existing templates.

One static mesh 6,576 triangles, 19,728 finite valid UV corners, two explicit URP material remaps sharing 1024x1024 authored calendar albedo and grain normal. Reimport of actual old/new FBXs verified exact evaluated envelope within 3.90e-9m, no degenerate triangles (minimum area 1.83e-7m²), no open/nonmanifold edges after 0.1µm weld. Five back-plane probes hit legacy wall standoff Y=.0140000m. Front lower corner curls toward room by 7.05mm relative to opposite edge. 5,964 front printed UV samples checked orientation; rendered typography confirmed left-to-right, no mirrored text. Front remains +Y.

Seven serialized ordinary room uses: four dedicated WallCalendar slots (exchange, keepsake-room, living-after, playroom-rabbit); three alternative ChildrensDrawing slots (photo-event, photographs-wall×2). No arena instances. Existing root offset (0,-.00049999356,0), serialized wall placement, original colliders/objects/room choices untouched by asset patch. No new collider, animation or scripts. Native Unity play mode has not been run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
