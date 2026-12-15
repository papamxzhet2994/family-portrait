# CHILDHOOD I: minor enemies

Four small actors are selected by the weighted version-2 room planner. The tutorial is unchanged; the first small enemies may appear from depth 2. CHILDHOOD II still uses its existing roster and recipe. Existing version-0/1 saves and replays keep their original selection.

| Actor | HP | Walk speed | Threat | Readable action |
| --- | ---: | ---: | ---: | --- |
| The Mite | 3.2 | 3.04 | 1 | Fast ground pursuit, a short amber tell and a short bite. |
| The Fly | 4.0 | 2.45 | 2 | Banks sideways and crosses low furniture with a short physical hop. It cannot pass through a tall partition or launch an attack during a crossing. |
| The Dustling | 3.5 | 1.10 | 1 | Slow, soft-bodied pursuer. Contact is announced by a brief twitch, then checks distance and line of sight again. |
| The Wind-Up | 6.6 | 1.68 | 2 | Rattling spring and an amber tell, then a clearly committed straight run followed by a stop. Its heading is locked before the run. |

Their standard damage is one point, with existing player invulnerability and knockback. The standard mix supports solos and mixed groups. The Mite and Dustling can fill the weak slots of the existing rare two-wave invasions; Fly and Wind-Up do not enter that pool. Ordinary actor duplicate caps, the one-invasion-per-floor limit, protected door lanes and the existing warning window on room entry all remain in force. Small actors never roll an elite form.

The cold insect shell and hook-jaws, veined fly wings, matted lint tufts, and scratched enamel toy with a cut-out key use separate authored meshes and mapped textures. The game prefabs have articulated parts and nine animation states per actor, six synthetic Foley clips per actor, and individual effect colors. Bestiary plates are rendered from the shipped meshes. No marketplace models or audio samples are used.

## Model detail pass

The Mite now has overlapping chitin plates and a split face seam. The Fly has a torn, asymmetric wing, additional branching veins and thorax bristles. The Dustling carries a torn scrap with exposed stitches. The Wind-Up has stamped panels, rivets, a spring collar and worn enamel. The 19 mapped surfaces now use 192 px color maps plus packed metallic/smoothness maps. Room lighting, spawn balance and the existing hitboxes are unchanged.

For repeatable camera review, set `FP_TEST_MINOR_GAMEPLAY` to an output folder and run `FloorPreviewTests.RecordPolishedMinorEnemiesInNaturalRooms` in PlayMode with graphics enabled. It captures the actual gameplay camera and PCM mix through Unity's encoder in seeded rooms 41 and 23. The preview enters each generated room directly and positions Adam before each take; actions on camera use the normal gamepad bindings.

## Verification

- 384 seeds on each of Normal and Hard, 5,600 planned fights. Each of the four appeared solo and in mixed groups in both modes. Normal had 20 planned invasions in 2,800 fights; Hard had 16 in 2,800.
- Native room-entry checks found Dustling in Hall Clock, Mite in Televisions, and Dustling and Wind-Up together in Sonya's Stacks on seed 41. Fly appeared with Whisper in Storage Paper on seed 23.
- Unity tests also exercised low and tall obstacles, Dustling contact damage, the unchanged Wind-Up dash heading, directional knockback, bestiary entries, and the previous room-entry and save rules.

## Rebuild

- Blender: run `blender -b --python SourceAssets/Enemies/ChildhoodI/build_minor_enemies.py` from the checkout root to recreate FBX, albedo maps and bestiary plates.
- Foley: run `python SourceAssets/Enemies/ChildhoodI/render_minor_foley.py`.
- Unity: **Family Portrait → CHILDHOOD I → Bake minor enemies** wires prefabs, surfaces, particles, animation clips and Foley. There is no runtime asset baking.
- New-run balance is in **Childhood I Floor → Procedural Encounters**. Existing mode/challenge pools or CHILDHOOD II are not edited.
