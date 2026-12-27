# Mr Cuddles — recorded Foley sources (CC0)

All five source recordings are licensed Creative Commons Zero 1.0; source pages were checked for the license. The preview URLs below are public high-quality audio previews; sound effects, not songs. The final mono 32 kHz PCM16 clips are short edits (resampled, equalized, layered and faded). No music or generated pitched tones. Download the original CC0 audio if rebuilding at source quality; the current clips were edited using the listed HQ previews.

| Input | Recording and author | Source |
|---|---|---|
| rip.wav | Cloth Rip Fast — Rudmer_Rotteveel | https://freesound.org/people/Rudmer_Rotteveel/sounds/591195/ ; https://cdn.freesound.org/previews/591/591195_4921277-hq.mp3 |
| cloth.wav | Fabric Rustle and Shuffle - Foley - Various sounds — khenshom | https://freesound.org/people/khenshom/sounds/527698/ ; https://cdn.freesound.org/previews/527/527698_6652872-hq.mp3 |
| soft.wav | Soft Impact - Pillow Hit — KoimeMatsuchiya | https://freesound.org/people/KoimeMatsuchiya/sounds/872227/ ; https://cdn.freesound.org/previews/872/872227_19256798-hq.mp3 |
| drop.wav | Luggage Drop 1.wav — stephenbist | https://freesound.org/people/stephenbist/sounds/434781/ ; https://cdn.freesound.org/previews/434/434781_3781190-hq.mp3 |
| stomp.wav | Stomp 2 — stewadosan | https://freesound.org/people/stewadosan/sounds/841140/ ; https://cdn.freesound.org/previews/841/841140_3330045-hq.mp3 |

License: https://creativecommons.org/publicdomain/zero/1.0/

Rebuild: convert each recording using `ffmpeg -i <file> -ar 32000 -ac 1 <input>.wav`, then run `python mix.py` (NumPy and SciPy). Copy output WAVs into `Assets/_Game/Audio/Boss/Resources/CuddlesFoley` keeping committed Unity metadata.

Visual references (not imported assets): Unity [Particle System renderer module](https://docs.unity.com/en-us/engine/6000.7/manual/visual-effects/particle-systems/particle-system-modules/part-sys-renderer-module), [Particle animating flipbooks](https://docs.unity.com/en-us/engine/6000.0/manual/visual-effects/particle-systems/configuring-particles/particle-animation), and [Realistic smoke with six-way lighting](https://unity.com/blog/engine-platform/realistic-smoke-with-6-way-lighting-in-vfx-graph). The project uses its existing pooled effect renderer with original closed, deforming cloth meshes and low smoke layers, rather than adding packages.
