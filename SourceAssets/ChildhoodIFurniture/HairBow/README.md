# Hair bow / CHILDHOOD I
Original vintage sage-green fabric ribbon hair bow with contrasting burgundy cinch, preserving the original bow's asymmetric broader/lower wing, shorter raised wing and color identity. Two physical thickened fabric ribbon loops form real openings: naturally curved folds and gathered fabric near center, actual rolled sewn hems, restrained tiny stitch geometry and a separate folded center wrap. No external model/artwork or unrequested additional accessory.

From repo root:
- `python SourceAssets/ChildhoodIFurniture/HairBow/make_texture.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/HairBow/make_bow.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/HairBow/audit_bow.py`
- `blender -b -P SourceAssets/ChildhoodIFurniture/HairBow/render_comparison.py -- before /tmp/fp-hairbow-before.png` (and equivalent after command).
- `python SourceAssets/ChildhoodIFurniture/HairBow/make_metadata.py` reproduces stable Unity metadata and material remap from the existing templates.

One static mesh 7,632 triangles, 22,896 finite valid UV corners, one explicit URP fabric material sharing 1024x512 original albedo and normal. Reimport of actual old/new FBXs verified exact legacy evaluated bounds within 1.12e-8m, no degenerate triangles (minimum area 9.13e-8m²), no open/nonmanifold edges after 0.1µm weld. Lower wing support ray .00999999m, matching old .01m contact (root offset Y=-.00999999m). Two vertical loop center rays at x=±.055m pass completely through actual openings. New and old min extent .060000m satisfies existing ordinary .05m thin-fit threshold; no fit guard changes necessary.

Ten ordinary serialized references: five one-choice bed slots at (.02,.571,.06) in gift-room, playroom-rabbit, playroom-truck, sonya-stacks, sonya-window; five dresser 3-choice alternatives at (.27,.953,-.191) in gift-room, keepsake-room, photo-event, photographs-wall×2. All original root placement, surface contact, choices and orientation preserved; none has added collider/components. No arena instances, no new collider, animation or scripts. Native Unity play mode has not been run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
