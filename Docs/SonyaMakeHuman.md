# Sonya MakeHuman V5 — source and asset credits

This is the adult Sonya model based on the V5 version approved by the project owner, with subsequent modest upper-torso correction V5b. V6 was rejected and is not included.

* Human base topology, official parametric targets, Mixamo Unity compatible rig, system assets (skin, eyes, brows, lashes, teeth, tongue, hair, denim and tee, sneakers): **MakeHuman Community**, official MPFB 2.0.18 system asset pack, **CC0 1.0**. https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html ; https://creativecommons.org/publicdomain/zero/1.0/ . Source archive: https://files.makehumancommunity.org/asset_packs/makehuman_system_assets/makehuman_system_assets_cc0.zip .
* **Elvaerwyn — Hooded Sweat Jacket 1** (`elvs_hooded_sweat_jacket1`, `ladieshoodiedown1`), 2018-04-17. **Creative Commons Attribution 2.5 Sweden (CC BY 2.5 SE)**, https://creativecommons.org/licenses/by/2.5/se/ . Source: http://www.makehumancommunity.org/node/1450 ; official asset pack https://files.makehumancommunity.org/asset_packs/shirts02/shirts02_ccby.zip . Adapted, recolored dusty rose, tailored to Sonya's adult anatomy and rigged for FAMILY PORTRAIT. License information: https://static.makehumancommunity.org/assets/assetpacks/faq.html .

The GPL MPFB add-on is an authoring tool only, not bundled in the game. Use Blender 5.2 and official MPFB 2.0.18 extension from https://extensions.blender.org/ ; source scripts describe local input assets. New source does not replace the old project until approved integration.

## Technical
`MouthOpen` and `Blink` retained on body; lashes include a corresponding `Blink`. Masks removed helper and obscured body vertices while remapping exact original indices. Generic animation rig with 64 bones; original bone names and rest matrices retained. FBX uses original portrait exporter Y-up/-Z forward, meter units; root offset grounds the evaluated shoe soles. Native Unity validation and animation retarget must be completed separately.
