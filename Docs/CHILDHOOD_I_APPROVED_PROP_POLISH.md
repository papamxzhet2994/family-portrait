# Childhood I — approved small prop and challenge door polish

Visual-only update approved after actual Blender 3/4 and 52-degree comparisons. Original slot GameObjects, variant selection, transforms, authored colliders and interaction logic remain the source of truth. This package does not change floor generation, encounters, items, camera, balance or music.

| Model | First-floor placements | Geometry and material |
|---|---|---|
| PortableTelevision | televisions-single | A real portable CRT with curved glass, handle and folded aerial, using existing FamilyCRT materials. 8,340 triangles. Horizontal envelope .560 x .447 m; original fitted envelope retained; measured native feet sit .0005 m above the actual sideboard. |
| OpenSeamRabbit | wardrobes, lost-corner, curse-faded-mirror, dinner-arena, mr-cuddles-arena, no-signal-arena | Reuses the approved SockRabbit textile atlas; repaired seam, soft shape and folded ear. 6,622 triangles; exact prior visual bounds. |
| BulkheadLight | hall-clock, hall-clock-shape, sonya-window, storage-paper, storage-stacks | Oval cast cage and fluted opal lens, reused enamel atlas and restrained URP emissive lens. 6,834 triangles; same mounted footprint. Five existing mounts and matching lights moved out of occlusion, including Sonya/stacks to adjacent west walls; original light settings and collider geometry retained. Model adds no light. |
| Challenge door | shared room connections | Four actual full/cut leaf/frame meshes with the existing door atlas, marked by a small rehearsal drum and crossed beaters. Same hinge pivot, module envelopes, clearance, colliders, lock and swing. |

The dedicated first-floor room dressing pass selects the three new props in their exact existing slots, including the rabbit in all three legacy boss arenas; other-floor prop catalogs are untouched. Door identity is shared by both ends of a connection: secret hides as ordinary, boss then treasure then shop retains priority, challenge follows, otherwise ordinary. No additional room type or mechanic.

Source assets and reproducible exporters are under SourceAssets/Environment/ChildhoodI and SourceAssets/ChildhoodIDoors/Challenge. Original material and texture references are reused; the only additional material is the opal lens. Blender 5.2 native FBX reimport verified bounds, UVs, material slots and triangle counts for all seven files; see the included audit JSON. These are geometry checks, not Unity gameplay claims.

Native verification: FirstFloorApprovedPropPolishTests, ChildhoodIDoorArtTests, existing furniture/CRT and door-travel tests. Real camera capture should confirm CRT feet rest on the fitted sideboard, rabbit visibility/support in wardrobe and boss arena, existing lamp practical and glow, and actual challenge-room doorway (both floors). Verify full/cut challenge modules in four directions, lock and hinge pose, symmetric graph identity, no added collider or lighting components, and unchanged old doorway priorities.