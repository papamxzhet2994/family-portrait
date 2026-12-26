# CHILDHOOD I: classic enemy refresh

Recipe 5 applies to new ordinary first-floor runs. Recipes 0–4 continue to
generate their original rosters and use their original combat tuning. The
first combat room still introduces one Whisper with the previous tutorial
timings. Bosses, CHILDHOOD II and SCHOOL I are not part of this refresh.
The current branch remains a development branch.

| Creature | Silhouette and battle cue | HP | Walk | Tell |
| --- | --- | ---: | ---: | ---: |
| Whisper | Long cloth shoulders, split frayed shroud; plants before a short committed lunge | 6.6 | 1.94 | .43 s |
| Watcher | Framed pale eye; braces and draws a short aim trace, fires, then strafes | 9 | 1.32 | .52 s |
| Toy | Broken wooden toy with rack teeth on its back; landing circle and planted recovery | 12.5 | 1.46 | .61 s |
| Crawler | Low, wide silhouette with trailing bindings; quick close snap and a sideways peel | 5.9 | 2.55 | .37 s |
| Mockery | Offset theatrical faces; alternates the existing projectile fans with a held tell | 11.8 | .85 | .59 s |
| Tantrum | Broad padded shoulders and one oversized fist; steadies before rushing, with a shorter announced enraged strike | 13.5 | 1.15 | .51 s |

Values are base ordinary-room values before challenge, health variant or
frenzy modifiers. A strike is still one damage unit; the goal is a better
response window, not arbitrary punishments. Group attack permission, entry
safety, cover and existing release paths remain in charge.

The six refreshed prefabs are isolated in ChildhoodIClassic. Their Blender
sources and new embedded clips, mapped wear textures and materials use the
same pivots, hurt volumes and attack sockets as the originals. The 41 Foley
cues are first-floor runtime overrides drawn from recorded material; no
shared mixer defaults or soundtrack were replaced. See the legacy Foley
source notes for licenses and rebuild instructions.

The planner keeps the existing budget, rare invasion and compact group
structure. The new recipe favors one classic paired with a smaller enemy when
both fit naturally, caps dangerous tools in the same regular group, and
keeps one backline slot. Melee pairs of second-wave minors remain possible.
Old weights stay serialized unchanged; the refresh weights are adjustable
on the first floor configuration without affecting recorded older recipes.

## Seed sweep

Windows Unity EditMode: 39 checks passed. Across 384 seeds on each difficulty,
recipe 5 generated 1,488/2,800 Normal and 1,355/2,800 Hard mixed old/new
fights (recipe 4: 997 and 959). Solo rooms still accounted for 878 Normal
and 1,019 Hard fights. Invasions remained rare at 20 and 16 respectively.
The sweep checked classic coverage, determinism, backline and bruiser caps,
the original tutorial roster, and save-version round-tripping.

[Основной визуальный референс проекта — Little Nightmares](ArtDirection.md).
