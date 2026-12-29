# HardshellSuitcase — original closed vintage suitcase

Visual-only FAMILY PORTRAIT CHILDHOOD I replacement. Rounded stiff cognac leather-covered case, gentle convex lid with pressed relief, separate rolled piping/seam, aged corner protectors, old brass latch hardware, genuine thick oval top handle, ground bumpers. Original procedural leather texture with asymmetric rubbed corners, minor scrapes and localized stains. One mesh/material, 7636 triangles, 1536x1024 albedo and metallic/smoothness maps.

Legacy FBX reimport measured asymmetric AABB exactly X [-.310,.310], Y [-.116999991,.1405000687], Z [.0009999856,.5531679392] (Blender +Y front, -Z Unity forward/export Y-up). Existing old latch details are near upper +Y, and handle is above body. New geometry preserves exact orientation, asymmetric bounds and origin. It stays closed: existing QuietRoomProp uses original named anchor and does not animate a lid. Existing root collider, slot, seed, placement and interaction remain untouched. Two Blender model previews; not Unity capture.

## Rebuild
```powershell
$asset=Join-Path $PWD 'Assets/_Game/Resources/ChildhoodIFurniture/HardshellSuitcase'
$source=Join-Path $PWD 'SourceAssets/ChildhoodIFurniture/HardshellSuitcase'
blender -b -t 2 -P "$source/make.py" -- $asset
& "$source/metadata.ps1" -RepoRoot $PWD -Output $asset
blender -b -t 2 -P "$source/verify.py" -- $asset
```

Integrate after user approval: copy resource folder and sibling .meta, source folder to SourceAssets/ChildhoodIFurniture/HardshellSuitcase, add one HardshellSuitcase case to ChildhoodIFurnitureArt.ModelPath (CHILDHOOD I scope). Do not alter legacy collider/anchor or QuietRoomProp logic; retain existing other-floor legacy visuals.
