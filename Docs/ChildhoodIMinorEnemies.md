# CHILDHOOD I: minor enemies

Four small actors were introduced in version 2 of the weighted room planner. New CHILDHOOD I runs use [recipe 4](ChildhoodISecondWave.md); recipe 3 introduced packs. The tutorial is unchanged; the first small enemies may appear from depth 2. CHILDHOOD II still uses its existing roster and recipe. Existing version-0/1/2 saves and replays keep their original selection.

| Actor | HP | Walk speed | Threat | Readable action |
| --- | ---: | ---: | ---: | --- |
| The Mite | 3.2 | 3.04 | 1 | Fast ground pursuit, a short amber tell and a short bite. |
| The Fly | 4.0 | 2.45 | 2 | Banks sideways and crosses low furniture with a short physical hop. It cannot pass through a tall partition or launch an attack during a crossing. |
| The Dustling | 3.5 | 1.10 | 1 | Slow, soft-bodied pursuer. Contact is announced by a brief twitch, then checks distance and line of sight again. |
| The Wind-Up | 6.6 | 1.68 | 2 | Rattling spring and an amber tell, then a clearly committed straight run followed by a stop. Its heading is locked before the run. |

Their standard damage is one point, with existing player invulnerability and knockback. The standard mix supports solos and mixed groups. The Mite and Dustling can fill the weak slots of the existing rare two-wave invasions; Fly and Wind-Up do not enter that pool. Ordinary actor duplicate caps, the one-invasion-per-floor limit, protected door lanes and the existing warning window on room entry all remain in force. Small actors never roll an elite form.

The cold insect shell and hook-jaws, veined fly wings, matted lint tufts, and scratched enamel toy with a cut-out key use separate authored meshes and mapped textures. The game prefabs have articulated parts and nine animation states per actor, six authored Foley clips per actor, and individual effect colors. Bestiary plates are rendered from the shipped meshes. No marketplace models are used. The recorded Foley sources and credits are in [Foley/README.md](../SourceAssets/Enemies/ChildhoodI/Foley/README.md).

## Model detail pass

The Mite now has overlapping chitin plates and a split face seam. The Fly has a torn, asymmetric wing, additional branching veins and thorax bristles. The Dustling carries a torn scrap with exposed stitches. The Wind-Up has stamped panels, rivets, a spring collar and worn enamel. The 19 mapped surfaces now use 192 px color maps plus packed metallic/smoothness maps. Room lighting, spawn balance and the existing hitboxes are unchanged.

For repeatable camera review, set `FP_TEST_MINOR_GAMEPLAY` to an output folder and run `FloorPreviewTests.RecordPolishedMinorEnemiesInNaturalRooms` in PlayMode with graphics enabled. It captures the actual gameplay camera and PCM mix through Unity's encoder in naturally generated rooms. It prefers the original seeds 41 and 23, then searches alternate seeds if the current recipe has a different roster. The preview enters each generated room directly and positions Adam before each take; actions on camera use the normal gamepad bindings.

## Recorded creature Foley

- **Mite:** short dry scuttles and shell cracks, edited from twig snaps; a double click precedes its bite.
- **Fly:** a recorded housefly, shaped into brief passes and a distinct rise before the attack. No looping buzz.
- **Dustling:** cotton, paper and a muted wooden impact instead of a low synthetic beep.
- **Wind-Up:** real toy winding and spring run. The ratchet winds before the dash, followed by a short release.

Six cues per actor (24 WAVs) replace the oscillator-derived pass while retaining
the prefab links. Quiet movement is distance-weighted, globally spaced and uses
only spare effects channels. During a minor enemy warning, the quiet movement
and spawn layer yields instead of masking the tell. Attack timings, player
effects and music are unchanged.

Validated with 12 Unity PlayMode tests: imported mono PCM levels and tell lengths, mixer headroom, movement suppression, and playback in generated rooms. All four enemies and two live packs were recorded with Unity audio.

## Room packs (encounter recipe 3)

Ordinary rooms can roll one compact pack of 3-4 small foes per floor. The pack roll is 38% per eligible room, not 38% of all rooms. Tutorial, danger, narrow, Quiet Day, and non-group encounters are excluded; the pack respects the original room's threat budget and the per-actor caps. The separate rare two-wave invasion rule remains in place. Wind-Up keeps its normal independent/mixed-group role.

Pack members start in the same patch of navigable floor, 1-2.45 metres apart and at least 4.5 metres from Adam's entry. Every actual entrance must support the full pack; otherwise the ordinary roster is used regardless of which door the player took. They approach loosely and fan out near Adam; existing collision avoidance, room-entry protection and attack-lane arbitration still apply. The lighter stagger does not lift the transition gate or shorten attack tells.

Configuration: **Childhood I Floor / Procedural Encounters / Pack Chance, Packs Per Floor**. Start a new run to use recipe 3. For live proof, run PlayMode test `FloorPreviewTests.LiveMinorPacksSpawnTogetherAndPursueAfterEntry`; set `FP_TEST_PACK_GAMEPLAY` to an output folder to also record two rooms from the normal gameplay camera.

## Verification

- Recipe 3, 384 seeds per difficulty: pack plans on 220 Normal / 233 Hard seeds, six pack compositions. Normal retained 917/2,800 solo rooms and 20 planned invasions; Hard retained 1,049/2,800 solo rooms and 16 planned invasions. Counts are before physical placement fallback.
- Recipe 3 PlayMode: full live packs of three in seeds 23 (Storage Paper), 125 (Playroom Rabbit), and 13 (Hall Shoes); each started separated from Adam, advanced and attacked. The first two were recorded with ordinary gamepad movement and fire. Nine EditMode and ten targeted PlayMode tests passed.
- Recipe 2: 384 seeds on each of Normal and Hard, 5,600 planned fights. Each of the four appeared solo and in mixed groups in both modes. Normal had 20 planned invasions in 2,800 fights; Hard had 16 in 2,800.
- Native room-entry checks found Dustling in Hall Clock, Mite in Televisions, and Dustling and Wind-Up together in Sonya's Stacks on seed 41. Fly appeared with Whisper in Storage Paper on seed 23.
- Unity tests also exercised low and tall obstacles, Dustling contact damage, the unchanged Wind-Up dash heading, directional knockback, bestiary entries, and the previous room-entry and save rules.

## Rebuild

- Blender: run `blender -b --python SourceAssets/Enemies/ChildhoodI/build_minor_enemies.py` from the checkout root to recreate FBX, albedo maps and bestiary plates.
- Foley: run `python SourceAssets/Enemies/ChildhoodI/render_minor_foley.py`.
- Unity: **Family Portrait → CHILDHOOD I → Bake minor enemies** wires prefabs, surfaces, particles, animation clips and Foley. There is no runtime asset baking.
- New-run balance is in **Childhood I Floor → Procedural Encounters**. Existing mode/challenge pools or CHILDHOOD II are not edited.

[Основной визуальный референс проекта — Little Nightmares](ArtDirection.md).
