# CHILDHOOD I: classic model and attack-visual audit

## Scope

- Load the existing six refreshed ChildhoodIClassic prefabs for every first-floor encounter recipe, including old Continue layouts, tutorial, explicit challenge runs and inactive reserve waves. Their serialized tuning and CharacterController geometry exactly match the old six prefabs.
- The existing recipe-dependent pressure, legacy refresh and balance gates stay unchanged. Current deeper combat gets the same recipe modifiers it received before; tutorial and recipe 0/challenges do not acquire the newer balance. The second-floor guest selection is unchanged.
- Big Mouth MilkTeeth uses actual low enamel emerging inside the original socket footprint, with shallow branching floor fissures rather than a filled target/countdown. Knell uses a broken early crest and irregular ground fissures on the danger side of the safe gap. Both use the existing mouth breath and animation rather than mouth-local target rings. The full damaging eruption/crest, timings, damage, attack selection, safe sector, rewards and model remain unchanged.
- No changes to camera, music, sound slots, shaders/material assets, generation, other bosses or floor-II roster. Historical saves which reuse Big Mouth share its presentation, not any new floor mechanics.

## Verification

Windows Unity 6000.3.19f1, separate QA project: 13/13 PlayMode checks passed twice (initial and final visual pass). The final run included:
- All five BigMouthDentitionTests, covering low pre-contact teeth, real contact meshes, socket footprint and crest safe-sector alignment, pause, hit at most once, dodge, fatal cancellation and reward.
- Real explicit Dead Silence challenge, older recipe 0 tutorial and dormant reserve cue check, current recipe 6 tutorial and standard combat, and all six refreshed versus legacy prefab collider/tuning comparisons.
- All fifteen current basic/minor solid strikes and both live Watcher timing/aim regressions.
- A temporary native capture test using the normal game camera produced 1280×720 warning, active and recovery frames for MilkTeeth and Knell, plus live old-recipe tutorial/solid strike and explicit challenge. The capture-only hooks were removed after verification; twelve regression checks remain in the project.
