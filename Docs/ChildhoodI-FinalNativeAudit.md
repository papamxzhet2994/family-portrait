# CHILDHOOD I: final native combat and campaign audit

Verified in Windows Unity 6000.3.19f1, on the full-game QA checkout of main `5beefdfd` with the narrow fixes in this change. The user's ordinary editor, scene files, camera, balance, music, and saves were not intentionally changed by this audit.

## Results

| Initial native Test Runner group | Passed | Total |
|---|---:|---:|
| A: boss attacks, contact, recovery, finale, laboratory | 33 | 36 |
| B: enemy attacks, models, audio, entrance placement, crowds, procedural waves | 59 | 60 |
| C: intro, campaign doors/items, challenge, save/restore, floor handoff | 29 | 32 |
| D: No Signal assets, attack cue durations, safe static lane (EditMode) | 9 | 9 |
| Initial total | 130 | 137 |

All seven initially failing assertions subsequently passed after the verified changes below. This is a union of original and focused repeat runs, not a claim that one untouched full suite passed. The extra actual first-floor Mr. Cuddles/No Signal fatal cleanup test also passed. All ten Inhale tests were rerun together (10/10); both retained native boss-lab tests were rerun on the final source (2/2). The temporary frame-by-frame diagnostic is not shipped.

### Failures and resolution

- **Big Mouth pause:** the VFX mesh could update once after a pause requested between Update and LateUpdate. Finish the restored additive actor pose but skip regenerating paper/air while timeScale is zero. Original exact mesh-bounds, attack-clock and player-position freeze assertions pass; all attack/control/damage assertions were preserved.
- **Big Mouth retreat:** a synthetic CharacterController had Unity's default 0.001 minMoveDistance, whereas actual HeroGameplay has 0. The uncapped test ran near 1,000 fps; a diagnostic recorded 865/865 accepted upward input samples, positive movement while fighting the pull, and 20/20 health on recovery. Match the test capsule to the authored player prefab, keeping the original +0.22 distance, control and zero-damage assertions. The full Inhale suite now passes without changing movement or suction balance.
- **Finale:** the Puppet Master deliberately releases rigid authored carving meshes, not a transient skinned fragment renderer. Verify this explicit rigid-mesh contract in the existing five-arena test, retain the transient-skinned assertions for other bosses, and additionally verify actual first-floor Cuddles/No Signal arenas. Reward/exit order, paused fragment motion, no remaining collision or live threats, and unchanged hero health are still asserted.
- **Window projection:** a windowless ordinary first-floor room must not project imaginary window light. Determine the expected key from the physical aperture, but still assert the atmosphere, door/contact/practical light renderer, shader validity, and absence of phantom shaft/haze. Seed 41 hall-shoes passed. Other grades and staged boss keys retain their existing contract.
- **Bedroom camera:** the old hardcoded 48 degrees assertion predates the approved 52-degree gameplay camera. Correct the test to 52, leaving the view-framing, walls, actual door path, encounter, revisit and restart checks intact.
- **Boss reward:** the old test predated the approved stock Adam reduction. With Silenced (+30%) and Broken Microphone (+20% damage, +19% radius), current composed values are 3.2 x 1.5 = 4.8 and .29 x 1.19 = .3451. Verify these instead of old 5.25/.3927. Reward, death threat clearance, reentry and exit checks still pass.
- **Safe rooms:** the old test blindly tapped at a fixed offset, which could be inside furniture or advertise a different interaction (e.g. Sonya's telephone). Require real missing health when needed and a capsule-clear point advertising the intended quiet prop, then ordinary gamepad South input. Event seed 3, Sonya seed 13 (4/6 HP, bandage prompt), Shop seed 1 and Abandoned seed 8 all consumed exactly once and persisted on revisit. No interaction logic changed.

## Retained native boss laboratory tests

`FamilyPortrait.Tests.FirstFloorAuditBossLabTests` uses the full-game developer BossAttackLab and its actual arena, difficulty, phase, target and attack controls; it never creates a normal run. Phase III covers all available moves, including normal and hard counterparts:

- Big Mouth: Shout, Spit, Bite, Laughter, Outburst, Milk Teeth, Knell, Inhale (8).
- No Signal: Static, Broadcast, Cable, Scan, Raster, Ram, Reel (7).
- Mr. Cuddles: Hug, Leap, Stomp, Stitch, Button, Yarn, Carousel (7).

22 moves x two difficulties = 44 actual actions. Each must reach the active attack state and return Ready; the warning cannot damage the dummy. Hostile flight objects must visibly use native meshes, not a SpriteRenderer, and the obsolete Mr. Cuddles flat attack cue must stay hidden. The separate Ram/Reel test places the target in reachable contact and safe positions and verifies 99 versus 100 HP for each, without forcing a damage call or skipping attack time. This does not claim that every possible player path or build is tested.

Run in Unity Test Runner PlayMode or with `-batchmode -runTests -testPlatform PlayMode -testFilter FamilyPortrait.Tests.FirstFloorAuditBossLabTests` in an isolated QA project. Capture real laboratory-camera PNGs optionally with the environment variable `FP_FINAL_BOSS_CAPTURE_DIR` pointing to an output folder (not Assets); no captures are required for tests. The original captured pass produced 39 frames including all 22 Normal active attacks and selected Hard/warning states. Captures are laboratory camera views, not ordinary campaign HUD screenshots.

Campaign coverage includes the current intro (seek through authored cues and real handoff, not a full-duration cinematic watch), skipping, reward transactions, checkpoint restoration, boss exit I -> II, second-floor reward restoration and school death restarting on I. Minor/classic enemy coverage includes actual spawned groups, collisions, 3D strikes, stage entrances, tutorial/challenge bindings, authored Foley and deaths. The opt-in autonomous full-run balance measurements, all possible procedural seeds and manual extended player sessions are outside this run; no performance or universal bug-free claim is made.
