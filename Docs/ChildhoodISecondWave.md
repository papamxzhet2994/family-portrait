# CHILDHOOD I: second wave of minor enemies

A new campaign starts with encounter recipe **4**. Existing recipes 0-3
retain their original rosters; CHILDHOOD II and SCHOOL I are unchanged.
Room completion only occurs after real live enemies have finished their defeat
sequence. Stable checkpoints reconstruct unvisited fights from the saved recipe.

| Actor | HP | Threat | Warning and counterplay |
| --- | ---: | ---: | --- |
| The Tick | 5.4 | 2 | Crouches for .46 s and marks its landing. It cannot turn after committing, and only the descending end of the .38 s hop deals damage. |
| The Spitter | 5.6 | 2 | Keeps roughly 4.5 m of space and shows a short directional tell for .48 s. One normal hostile spit projectile, no spread or tracking. |
| The Popper | 4.7 | 2 | Swells for .78 s. The outline shows the 1.65 m burst radius. Leave the outline, take cover, or defeat it before the burst. A self-burst cannot trigger enemy-kill procs. |
| The Splitter | 5.0 | 3 | Shuffles and makes short close lunges. Defeat exposes two 1.7 HP whelps on legal cells. The whelps cannot divide again and count toward clearing the room, not extra bestiary entries. |

Ordinary encounters can contain isolated enemies or mixed roles. A separate
rare same-species pairing roll adds at most one pair per floor in suitable
ordinary rooms. It uses the same threat budget. Mixed rooms retain the single
ranged slot, never include more than two high-pressure roles from the new group,
and remain capped at five bodies even after a split. The new foes are not eligible
for the rare two-wave invasion pool or elite variants. The tutorial is unchanged.

Whelps inherit the shared room gate, attack arbitration, collision/knockback and
item damage system. Children are claimed before the defeated parent releases its
room slot. Placement avoids the player, allies, doors, solid obstacles and planned
moving hazards; if geometry gives fewer than two legal cells, only valid children
are spawned rather than trapping the run. Whelps do not spawn Inner Demons shades.

## Art and audio

Four original articulated Blender models use individually painted 192px color and
packed metallic/smoothness textures, and shipped bestiary portraits. Each has
nine authored Unity motion states. The whelp uses one half of the Splitter
silhouette. Distinct directional accents, impact particles and warnings share
the existing accessibility-scaled rendering system.

Twenty-four recorded Foley cues share the reserved warning and low-priority
movement system. See [Foley sources and credits](../SourceAssets/Enemies/ChildhoodI/Foley/SecondWave.md).

Rebuild the mesh and maps with **Blender --background --python
SourceAssets/Enemies/ChildhoodI/build_second_wave.py**, render the cues with
**python SourceAssets/Enemies/ChildhoodI/render_second_wave_foley.py**, then use
**Family Portrait / CHILDHOOD I / Bake second-wave minor enemies** in Unity.

To record seeded live gameplay, set **FP_TEST_SECOND_WAVE** to an output folder and
run **FloorPreviewTests.LiveSecondWaveShowsAllFourAttacksAndSharesTheItemPipeline**
with graphics enabled. The fixture enters naturally generated rooms and chooses a
clear starting position; movement and attacks in the takes are real game input.

## Silhouette and surface pass

- Tick now has a chipped slate arrowhead, layered pale saddle plates, high
  leg joints and forked mandibles. It separates visually from the round,
  rusty Mite when they share a room.
- Spitter has a wider, crooked mouth, recessed palate, separate tongue,
  uneven teeth and cheek pouches. Both jaws still keep their authored sockets.
- Popper uses uneven pressure lobes, forked raised veins and recessed valves;
  the new parts remain attached to the animated sack, not the hit collider.
- Splitter's different caps and the exposed pink fibres mark the split seam.
  The whelp still uses a single lobe and omits the connecting fibres.

Models were reimported into Blender for UV, material and ground alignment
checks. The final FBXs have 3,940 / 7,488 / 9,024 / 5,804 triangles respectively.
Unity prefabs and bestiary plates were rebuilt. Enemy AI, hitboxes, timing,
audio and encounter recipes were not changed by this pass. All 11 targeted
Windows Unity PlayMode checks passed; the four models were recorded again
on the original four gameplay seeds.

## Creature animation pass

The same meshes now have distinct motion signatures in the top-down camera:

- Tick uses a low, braced crouch, pulls its legs up in the air and reaches
  into the landing before settling. Its world-space jump still drives height
  and impact; the rig does not apply additional root motion.
- Spitter draws back, opens its upper and lower jaws around the existing
  mouth socket and visibly recoils. Its throat compresses as the shot leaves.
- Popper rocks on its pads. The pressure sac and inset valves expand in
  broader, faster beats as the warning completes, without extra flashes.
- Splitter's halves move out of phase. They part as the parent collapses;
  a single whelp crumples without mimicking a second split.

Socket rotation and translation are authored in the creature's upright axes
and converted to the imported FBX basis. This preserves orientation and
distance despite the FBX root transform. Timing, physics, hitboxes, room
recipes and audio are unchanged.

## Verification

- Windows Unity: **34 EditMode** and **15 PlayMode** checks passed. Recipe 4 was
  swept over 384 seeds on each of Normal and Hard (5,600 planned fights). All
  four creatures appeared solo, in same-species groups and in mixed groups;
  878/2,800 Normal and 1,019/2,800 Hard fights remained solo. Planned invasions
  remained at 20 and 16 respectively.
- Live captures: Tick (seed 23, Televisions Twins), Spitter (81, Storage Paper),
  Popper (63, Hall Clock), and Splitter (13, Wardrobes). The playthrough used
  Broken Microphone and its visible mutation. Dead Pixels intercepted one
  real Spitter projectile; player-fired screams revealed exactly two Splitter
  whelps and the room stayed active until the last enemies were cleared.
- Tick held its heading when Adam moved during the tell. Popper damage was
  checked inside the radius, outside it, and through cover. Recipes 3 and 4
  now round-trip through the first-floor checkpoint validator and are rejected
  on the second floor.

[Основной визуальный референс проекта — Little Nightmares](ArtDirection.md).
