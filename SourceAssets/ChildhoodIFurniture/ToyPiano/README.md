# Toy piano / CHILDHOOD I
Original vintage miniature wooden toy upright piano with faded blue enamel, rounded carved casing, curved wooden side cheeks, molded lower and upper panels, dark wood plinth, aged brass maker's badge without a logo, rear sound grille and tiny hinge fittings. 12 individual ivory-white keys with rounded noses and slight wear/height variation and eight raised dark keys in conventional 2–3–2–1 layout when viewed from the player's side. The original size, color family, +Y front and broad flat support plane remain unchanged. No external model or artwork.

From repo root:
- `python SourceAssets/ChildhoodIFurniture/ToyPiano/make_texture.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/ToyPiano/make_piano.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/ToyPiano/audit_piano.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/ToyPiano/render_comparison.py -- before /tmp/fp-toypiano-before.png` (and equivalent after command).
- `python SourceAssets/ChildhoodIFurniture/ToyPiano/make_metadata.py` reproduces stable Unity metadata and material remaps from the existing material templates.

One static mesh 5,504 triangles, 16,512 finite valid UV corners, two explicit URP material remaps sharing 1024x512 authored albedo and normal. Reimport of actual old/new FBXs verified exact evaluated envelope within 2.98e-8m, no degenerate triangles (minimum area 1.94e-7m²), no open/nonmanifold edges after 0.1µm weld. Twelve white key ray samples .1301–.1319m; eleven between-key rays .117m; eight black keys .1470–.1480m. Thus real gaps and individually raised keys, not a painted keyboard. Five underside support probes hit the original floor plane within 0.04µm. The full flat bottom rests on existing furniture without protrusion.

Eight serialized ordinary room references: gift-room, playroom-rabbit, playroom-truck, toys-corner (two each). Four table-top slots at parent local (0.57,.753,-.13), three toy-trunk lid slots at (-.2,.493,.012) preserve 0.5mm original clearance above .4925m trunk lid; one independent floor location in toys-corner (4.9,0,4.52). Original root translation negligible .000000015m, existing parent slot orientation and selection remain untouched. No arena instances, no new collider, scripts or behavior. Native Unity play mode has not been run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
