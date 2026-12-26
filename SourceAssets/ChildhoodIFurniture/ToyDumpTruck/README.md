# Toy dump truck / CHILDHOOD I
Original vintage child's stamped/molded toy truck with mustard-yellow cab and faded blue tipping bed, chunky rubber wheels and rust-orange hubs, real axle shafts and curved wheel fenders, smoked blue front and side windows with rubber surrounds, molded headlights, separate radiator grille, bumper and door handles. The pressed blue bed is genuinely hollow with a rolled rim, external ribs, tailgate and hinge hardware. Static geometry follows old color scheme, +Y front, bulky toy proportions and four-wheel contact. No external model or artwork.

From repo root:
- `python SourceAssets/ChildhoodIFurniture/ToyDumpTruck/make_texture.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/ToyDumpTruck/make_truck.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/ToyDumpTruck/audit_truck.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/ToyDumpTruck/render_comparison.py -- before /tmp/fp-toytruck-before.png` (and equivalent after command).
- `python SourceAssets/ChildhoodIFurniture/ToyDumpTruck/make_metadata.py` reproduces stable Unity metadata and material remaps from the existing templates.

One static mesh 11,544 triangles, 34,632 finite valid UV corners, two explicit URP material remaps sharing 1024x512 authored albedo and normal. Reimport of actual old/new FBXs verified exact evaluated envelope within 2.38e-8m, no degenerate triangles (minimum area 1.77e-8m²), no open/nonmanifold edges after 0.1µm weld. Four wheel contact regions differ by less than .05µm and preserve the original floor plane. Nine ray samples on the true inner bed floor hit .15988m, two rolled rim samples .25272m, a 92.83mm actual cavity.

Five serialized references total: two ordinary rooms playroom-truck, toys-corner (one each), both in existing Игра на ковре slot with position (-.52,.025,-.57), root translation negligible .0000000298m. Three arena copies (dinner-arena, mr-cuddles-arena, no-signal-arena) excluded by runtime integration. Existing art root, transform, slot and gameplay are unchanged; no animation, new colliders or scripts. Native Unity play mode has not been run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
