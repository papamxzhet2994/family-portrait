# Address book / CHILDHOOD I
Original vintage closed pocket address book. Legacy tan cardboard face and burgundy binding preserved; aged printed title `АДРЕСНАЯ КНИЖКА`, tactile fabric spine, rounded cloth-covered boards, individually layered paper signatures and six real alphabet index tabs along fore-edge. Generic letter groups А–Г, Д–З, И–Л, М–П, Р–У, Ф–Я only; no personal addresses, telephone numbers, names or invented story details. Original old cover was plain cardboard with no meaningful text. No external model or artwork.

From repo root:
- `python SourceAssets/ChildhoodIFurniture/AddressBook/make_texture.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/AddressBook/make_address.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/AddressBook/audit_address.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/AddressBook/render_comparison.py -- before /tmp/fp-address-before.png` (and equivalent after command).
- `python SourceAssets/ChildhoodIFurniture/AddressBook/make_metadata.py` reproduces stable Unity metadata and material remap from the existing templates.

One static mesh 4,180 triangles, 12,540 finite valid UV corners, one explicit URP fabric/paper material sharing 1024x1024 original albedo and normal. Reimport of actual old/new FBXs verified exact legacy evaluated bounds within 1.49e-8m, no degenerate triangles (minimum area 9.02e-8m²), no open/nonmanifold edges after 0.1µm weld. Five horizontal underside support probes hit original Z=-.0010000m. Six physical index tab top rays ascend .01347–.0239985m; 1,920 front cover UV corners verified non-mirrored Cyrillic typography. Min extent .0340000m is genuinely below ordinary .05m guard, so runtime opt-in must use existing narrow thin-surface .02m exception for AddressBook only (no global fit tolerance change).

Eight ordinary serialized references, all three-choice variant parents and no added collider/components. Six bedside-cabinet anchors (-.91,.719,.84): gift-room, playroom-rabbit, playroom-truck, sonya-stacks, sonya-window, wardrobes. Two vanity tabletop anchors (-.1,.785,-.12): keepsake-room and sonya-window. Original root Y=.0010000095m, exact support/pivot/slot selection retained; bedside cabinet top .718m and vanity top .785m unchanged. No arena instances, no alternate resource, no new collider, animation or scripts. Native Unity play mode has not been run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
