# Sonya MakeHuman V5b

This packed Blender source is the approved adult Sonya V5 with corrected bust proportions, not the rejected fuller V6. It is editable and retains all original source masks, expression shapes and two relaxed inspection actions. See Docs/SonyaMakeHuman.md for license and attributions.

## Re-export from approved source
From the repository root, create a scratch build named `Builds/FP_DotSonyaPortrait_MakeHuman_V5b_20261230` and a `Source` subdirectory. Copy these source files into that `Source` folder. This preserves project source and generates only a separate Integration tree.

1. `blender -b -t 1 --python Builds/FP_DotSonyaPortrait_MakeHuman_V5b_20261230/Source/export_sonya.py -- Builds/FP_DotSonyaPortrait_MakeHuman_V5b_20261230`
2. `blender -b -t 1 --python Builds/FP_DotSonyaPortrait_MakeHuman_V5b_20261230/Source/verify_export.py -- Builds/FP_DotSonyaPortrait_MakeHuman_V5b_20261230`
3. Run `python Builds/FP_DotSonyaPortrait_MakeHuman_V5b_20261230/Source/generate_unity_assets.py Builds/FP_DotSonyaPortrait_MakeHuman_V5b_20261230` against the original baseline templates. In an already-integrated repo the credits method should not be injected again; preserve the existing attribution.

The export uses Blender 5.2, no external add-on necessary because source is packed. `export_manifest.json` and `reimport_audit.json` are audited results. V2-to-V5 construction scripts are retained for provenance with their stage-relative paths; regenerating original MPFB authoring mesh needs official CC0 system and CC-BY shirts02 asset packs and MPFB 2.0.18 (links in Docs). The generated game assets do not include the MPFB plugin code.
