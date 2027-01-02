# CHILDHOOD II - interior placement audit (2027-01-02)

## Scope and changes
- Apply a CHILDHOOD II-only placement pass after actual imported meshes, walls, and doors have been installed. Use fitted world geometry, including shaped room returns, instead of assuming rectangular rooms or relying on primitive marker positions.
- Move wall decorations onto plaster, avoiding actual seeded recesses, jambs, posts, risers and door openings. Keep tall wall furniture aligned along the perimeter and floor-supported.
- Preserve fitted assemblies (TV and cabinet, bedside furniture, bed and toy, kitchen cabinets and handles, bath/curtain/pipe, stair and rail). Ground the kitchen chair and seat the toy truck against the quilt.
- Place the photo drying rack along the east wall of the projection room, clear of the optical path. Do not shift the calibrated projector or its screen.
- Prefer perimeter positions for special-room stations and keep every original doorway approach, entry, reward and interaction accessible. Check physical route availability before accepting a candidate. Retain floor clutter, intended floating gameplay markers, and appropriate central gameplay furniture.
- Reuse the same placement pass for editor previews. Preserve the existing lighting, camera, balance, enemies and first-floor layout.

## Verification
- Unity final EditMode: 64 passed, 0 failed.
- Unity final PlayMode: 10 passed, 0 failed. The actual generated-room audit visited 33 distinct keys (25 active templates and 8 special-room overlays) at seeds 13, 59, 280 and 441; 33/33 doorway-route checks succeeded, issues file blank. Separate tests check Adam collision, tactical enemy entry/combat, hazards and story-world features.
- Runtime screenshot archive: 176 JPEGs, including entry and alternate camera views.
- Additional editor review: 43 PNGs including 27 template views and 16 alternatives; exit code 0. This covers the two historical templates separately from live generation.
- Measured contact samples across runtime entries/revisits: 186 wall groups, maximum separation from plaster 0.013 m; 412 wall-floor groups, lowest mesh point 0.003-0.006 m above the floor, maximum perimeter separation 0.367 m (includes setbacks and grouped assemblies). Floor-only clutter and intentionally sunk rugs are not wall-mounted.
- Checks are representative generated layouts and automated tests, not an exhaustive audit of every possible seed or a human full playthrough.
- Baseline screenshots are from the earlier ChildhoodII-2027-01-02 live audit; final comparisons use matching room/seed/view and the final PlayMode captures.
- Test source base: 425f029a. Latest main at preparation: c3d80b56 (intervening independent audit documentation and Sentis analytics flag; no overlapping placement source changes).
## Refinement 2
- After rejecting the first preview, audit uncovered additional authored props: move the telephone stand and its actual interactive telephone together, maintain the line of four benches, set split wardrobe panels and stripped mirror backboards at the perimeter and store loose cabinet fronts by the wall. Keep central combat hazards, breakables and gameplay rewards unchanged.
- Two additional EditMode regression cases pass (66/66 final). Final PlayMode 10/10; 33/33 generated room keys with usable door routes, zero reported audit issues.
- All newly classified samples are floor-supported at 0.006 m, around 0.065-0.070 m from the wall surface; four bench pieces remain grouped, telephone and stand remain paired. Verified matching real in-game frames in the telephone and luggage rooms.
## Refinement 3: orientation
- User specifically requested correct positions and rotations. All perimeter assemblies now orient against the actual selected wall or cutout return; doors/handles, furniture and objects on it are moved as a single rigid assembly. Corrected CRT screen direction independently from the display stand, aligned chairs upright and bed headboards against the wall, and limited decorative frame root roll without changing the authored distorted meshes. Long symmetric groups run along the walls. Tall posts and risers are excluded from placement.
- Final native EditMode: 69/69. PlayMode: 10/10. 33/33 generated room keys had usable routes and the issues file is empty. Added tests for a rotated TV and stand, cabinet body/door/handle, and upright chair.
- Across runtime visits and revisits, 483/483 wall-floor assembly samples had a matching wall-facing/parallel heading (0.0 degrees reported error, rounded to one decimal). Bottom clearance 0.006 m; max measured setback 0.070 m from wall. All 186 wall-mounted samples have max gap 0.013 m. Real PlayMode final matching camera comparisons include TV, kitchen chair and nursery bed. Those counts are sampled groups, not unique models or every possible seed.