# Desktop tower / CHILDHOOD I
Original aged early-2000s narrow home ATX tower. Warm ivory ABS molded facade, stamped steel removable side panels with pull-grip, louvers and service fasteners, three individual charcoal drive bays (optical tray, second bay, floppy opening), molded power key with tiny power icon, reset and subdued non-emissive green indicators, genuine recessed lower intake grille, rear PSU fan grille and expansion I/O, four separate rubber feet. The old model's +Y front, approximate shape, power-key offset and legacy proportions are preserved. No external model or artwork.

From repo root:
- `python SourceAssets/ChildhoodIFurniture/DesktopTower/make_texture.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/DesktopTower/make_tower.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/DesktopTower/audit_tower.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/DesktopTower/render_comparison.py -- before /tmp/fp-tower-before.png` (and equivalent after command).
- `python SourceAssets/ChildhoodIFurniture/DesktopTower/make_metadata.py` reproduces stable Unity metadata and material remaps from the existing templates.

One static mesh 10,352 triangles, 31,056 finite valid UV corners, two explicit URP material remaps sharing 1024x512 authored albedo and normal. Reimport of actual old/new FBXs verified exact evaluated envelope within 5.96e-8m, four feet on contact plane, no degenerate triangles (minimum area 4.23e-8m²), no open/nonmanifold edges after 0.1µm weld. Intake front-to-back ray samples confirm openings 7.925mm recessed from rails, not a decorative opaque image. Five top support rays hit .5500000m, preserving original top surface. No gameplay or component edits in this asset patch.

Two serialized references in first-floor ordinary rooms sonya-stacks and sonya-window (one each), no arena instances. Parent runtime integration preserves root, placement and existing collider/layout. Native Unity play mode has not been run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
