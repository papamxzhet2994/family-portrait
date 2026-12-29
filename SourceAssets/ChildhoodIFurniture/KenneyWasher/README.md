# KenneyWasher — original vintage front-loading automatic washer

Visual-only FAMILY PORTRAIT CHILDHOOD I replacement. Rounded cabinet, separate flat top, classic analog controls, old detergent drawer, chrome porthole with inner sealing rings, rounded smoked glass, Bakelite grip, filter access hatch. Painted original texture atlases use cool cream enamel, hard-water rings and drips, small edge chips and local oxidation (not all-over grime). One mesh/material, 9920 triangles, 1536x1024 albedo and metallic/smoothness maps.

The legacy FBX was reimported before fabrication: dimensions 0.7219149 x 0.7219149 x 0.870 m (Blender X width, Y depth, Z height), confirmed front Blender +Y, matching source adapter Mesh.face transforms OBJ coordinates to (-x,-z,y). New geometry preserves exact orientation and legacy dimensions. The top surface reaches .87 m, preserving existing FoldedBlankets authored at .873. Existing root collider, slot, seed, gameplay and all other props remain untouched. Two Blender model previews; not Unity capture.

## Rebuild
```powershell
$asset=Join-Path $PWD 'Assets/_Game/Resources/ChildhoodIFurniture/KenneyWasher'
$source=Join-Path $PWD 'SourceAssets/ChildhoodIFurniture/KenneyWasher'
blender -b -t 2 -P "$source/make.py" -- $asset
& "$source/metadata.ps1" -RepoRoot $PWD -Output $asset
blender -b -t 2 -P "$source/verify.py" -- $asset
```

Integrate after user approval: copy resource folder and sibling .meta, source folder to SourceAssets/ChildhoodIFurniture/KenneyWasher, add one KenneyWasher case to ChildhoodIFurnitureArt.ModelPath. No collider replacement.
