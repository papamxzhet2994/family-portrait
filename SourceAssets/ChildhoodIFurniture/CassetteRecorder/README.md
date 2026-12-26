# Cassette recorder / CHILDHOOD I
Original vintage compact mono dictaphone replacing the existing brown Stage04 prop. Authentic split Bakelite-style shell with rounded stepped profile, four rubber support feet, transport recess and five individually sculpted keys in legacy color order (record red on left from the front), muted teal cassette face with separately shaped spoked hubs and visible tape path, recessed speaker with 14 by 9 open dark grille cells and backing, thumb wheel and jack sockets. No external model or artwork. This is the room prop, not the reward pickup or active-item logic.

From repository root:
- `python SourceAssets/ChildhoodIFurniture/CassetteRecorder/make_texture.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/CassetteRecorder/make_recorder.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/CassetteRecorder/audit_recorder.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/CassetteRecorder/render_comparison.py -- before /tmp/fp-cassette-before.png` (and equivalent after command).
- `python SourceAssets/ChildhoodIFurniture/CassetteRecorder/make_metadata.py` reproduces stable Unity metadata and material remaps from the existing chair templates.

One static mesh, 8,448 triangles, 25,344 finite valid UV corners, two explicit URP material remaps sharing a new 1024x512 albedo and normal atlas. Standard FBX -Z forward/Y up, Blender front +Y. Reimport of actual old/new FBXs verified exact legacy evaluated bounds within 1.5e-8m, all four feet on contact plane, no degenerate triangles (min area 6.50e-9m²), no open/nonmanifold edges after 0.1µm weld. 84 interior speaker-hole rays hit backing .0932143m; corresponding rails .0994286m, difference 6.21mm. Bezel .1015m and cassette face .0968393m give a genuine 4.66mm recess.

Existing legacy ordinary room placements: keepsake-room, living-after, living-set, photo-event, photographs-wall, sonya-stacks (one each), televisions-single, televisions-twins (two each), total ten in eight prefabs. Three arena instances (dinner-arena, mr-cuddles-arena, no-signal-arena) excluded by runtime integration; old FBX, colliders, pilot-light attachment and original placement are untouched. Native Unity play mode has not been run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
