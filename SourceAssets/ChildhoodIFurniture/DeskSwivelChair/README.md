# Desk Swivel Chair / CHILDHOOD I
Original shaped replacement for the Stage04 DeskSwivelChair: a worn sage upholstered household computer chair with molded curved back shell, shallow saddle and waterfall seat, upholstered welt, bent support bracket, telescoping gas cylinder, height lever and five cast spokes with dual casters. Authored geometry and original deterministic atlases are included; no downloaded model or artwork.

From repository root, run:
- `python SourceAssets/ChildhoodIFurniture/DeskSwivelChair/make_texture.py` (Pillow + numpy).
- `blender -b -P SourceAssets/ChildhoodIFurniture/DeskSwivelChair/make_chair.py` (Blender 4.3).
- `blender -b -P SourceAssets/ChildhoodIFurniture/DeskSwivelChair/audit_chair.py`.
- `blender -b -P SourceAssets/ChildhoodIFurniture/DeskSwivelChair/render_comparison.py -- before /tmp/fp-swivel-before.png` and corresponding `after` call.

Export is static FBX, standard -Z forward/Y up, one authored mesh, two explicit URP material remaps sharing one 1024px albedo and one normal atlas. Blender source front +Y. 11,496 triangles; reimport checked all 34,488 UV corners finite and in [0.015,0.985], no zero-area triangles (minimum area 3.14e-6m²); floor contact at five pairs of wheels. New exact evaluated bounds in Blender (-.316000015,-.309999764,0) to (.262524754,.300533861,.940000117): match legacy mesh within 2e-7m. Seat ray samples x=0/±.1 and y=0/±.1 are .5127–.5173m versus legacy .52m; the shallow cushion sag is intentional. Front orientation and overall collision envelope preserved.
The original legacy FBX and Collider, room placement, yaw, and procedural room choices are untouched. Two existing eligible placements (sonya-stacks, sonya-window) use the same Study corner slot; no gameplay code interacts with the chair. Unity runtime check remains pending.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
