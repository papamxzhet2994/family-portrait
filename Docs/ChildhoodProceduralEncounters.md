# CHILDHOOD combat generation

This pass changes only normal generated combat nodes in CHILDHOOD I and II. It uses existing actors, rooms, hazards and difficulty settings. Bosses, scripted challenges, SCHOOL I and the first-room tutorial retain their existing recipes. The CHILDHOOD II Twins stay a linked pair.

## How to tune

Open the CHILDHOOD I or CHILDHOOD II Floor Configuration asset and edit **Procedural Encounters**. Each actor uses its stable archetype name (not a localized display name), a threat cost, relative selection weight, minimum depth/room area, and a duplicate cap. A zero weight excludes the actor from the corresponding weighted pool. For an invasion, use the separate invasion weight. If no configured roster can run, the room falls back to the existing safe encounter rather than requiring an unavailable prefab.

Ordinary roster sizes have separate weights for one through five actors. Floor, depth, difficulty, available space and room modifiers determine the available threat budget and slots. A weaker pursuer leaves space for more actors; higher-cost bruisers and projectile enemies trade away slots. Narrow rooms use a lower budget and a count cap. Large rooms do not get an invasion simply because they are large: invasions require a late ordinary room and a separate rare roll (3% on I / 4% on II per eligible room, at most one per floor). They use 10–12 lighter versions of existing enemies, split into waves of five or six; variants do not stack on those actors. Normal enemy base stats are unchanged.

The roster uses an independent seed stream, so rerolling combinations does not shift room layout, doors, props, hazards, or boss selection. Room theme changes weights rather than forcing a combination. Repeating a roster in a connected room has a larger penalty than reusing it elsewhere on the floor. The spawn seed includes the arrival side. The same seed, mode, difficulty/settings, unlocks, modifiers and entrance reproduce the same encounter; adjacency penalties are evaluated in fixed depth/id order, not visit order. Existing state-dependent mechanics (like Family Pressure) still use run state.

Actual spawn clearance is checked against the room's colliders, the navigable area and all exits using EncounterSpace. Invasions must fit both waves from every entrance or fall back to a normal fight. Reinforcements check Adam's current location and hazards again before appearing. The opening protection from the doorway fix still applies. Seeded spawn points therefore need not be identical when entering through a different door.

A new save/history field stores the encounter recipe version, not an inline copy of each live actor. Older saves and recorded recipes without the field keep version 0. Keep old planner behavior intact when changing its version; tuning changes can change results for new runs using that version. Start a **new run** to test the new recipe.

## Movement, opening attacks and physical clearance

- Actual arrival, door lanes, furniture and the swept footprint of a moving CHILDHOOD II obstruction are reserved before selecting spawn positions. For a late wave, the director still checks Adam's live position and the currently busy hazards. An unplaceable reinforcement doesn't appear at an unsafe fallback point.
- In the new recipe, enemies may approach during the pan, but can't start a tell, counterattack or attack until the scene is revealed, the new camera frame has settled, and Adam has control. A hidden curtain or loss of control also stops already-started regular enemy attacks from resolving. Watcher uses a short visible tell rather than a silent follow-up. Enemies still deal damage through their existing attack hit volumes or projectiles, not simply from touching Adam while walking.
- The room shares one inexpensive route grid around fixed furniture. It is refreshed only when the target moves to a different cell; physical checks handle doors, moving props and bodies locally. Allies yield sideways using their physical radius, and some followers peel away instead of all pressing into Adam at once. Pursuit speed and recovery vary slightly and deterministically by room and slot. The steering does not alter a committed dash or override physical knockback.
- Existing models, enemy types, objective rooms and boss patterns are unchanged. Standard invasions still use at most six actors at once. The movement stress fixture deliberately goes beyond that number, without changing encounter limits.

## Validation

The EditMode sweep uses 768 distinct seed values in each of four floor/mode combinations (3,072 generated layouts, 24,790 planned combats). Normal: 31 planned invasions in 5,617 fights on I and 61 in 6,778 on II. Hard: 26/5,617 and 53/6,778. These are counts before geometry can reject a large encounter. Every sweep checks deterministic ordered actors, variants and budgets, legal wave sizes, cramped-room caps, and variety/repetition. Combined adjacent repeats: 210/24,092 sampled combat connections. All four combinations generated sizes 1, 2, 3, 4, 5 and 10–12.

`ProceduralChildhoodEncounterTests` checks the planner. `FloorPreviewTests.AuthoredRoomRunsProceduralInvasionAsTwoDoorSafeWaves` uses an actual generated room and the normal room-entry code, with the invasion roll forced only in the fixture, to exercise clearance, the waves, and the checkpoint recipe.

[Основной визуальный референс проекта — Little Nightmares](ArtDirection.md).
