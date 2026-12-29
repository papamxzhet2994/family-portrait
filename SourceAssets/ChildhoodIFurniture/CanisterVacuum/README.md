# CanisterVacuum V2 — worn cylindrical retro Soviet-style floor vacuum

Visual-only FAMILY PORTRAIT CHILDHOOD I replacement. Substantially redesigned horizontal dark-green pressed steel barrel, rounded removable dust-bag cap, rolled tarnished nickel end rims, aged metal clasps and switch, dark wheels with metal hubs, low carry grip and actual rear ventilation. A genuine curved, fabric-over-rubber suction hose uses a longitudinal/circumferential UV unwrap with fine braided texture and an asymmetric flattened bend; old telescoping nickel wand and sloped metal floor head replace the modern-looking plastic appearance of V1. Local peeled enamel, oxidized chips, abrasion and tarnish are original procedural texture work. One mesh/material, 11676 triangles, two 1536x1024 maps.

Exact legacy asymmetric AABB is X [-.4596880376,.20710000396], Y [-.3089876771,.7149999738], Z [.0024998847,.8196642399]; pivot zero. The original wand is on Blender -X and +Y, body and wheels behind; new geometry preserves overall AABB, pivot and placement of these subregions. Existing obstacle root collider, slots, seed and placement remain untouched. Two authentic 600 px Blender model previews; not Unity capture. V1 is preserved separately.

## Rebuild
```powershell
$asset=Join-Path $PWD 'Assets/_Game/Resources/ChildhoodIFurniture/CanisterVacuum'
$source=Join-Path $PWD 'SourceAssets/ChildhoodIFurniture/CanisterVacuum'
blender -b -t 2 -P "$source/make.py" -- $asset
& "$source/metadata.ps1" -RepoRoot $PWD -Output $asset
blender -b -t 2 -P "$source/verify.py" -- $asset
```

Integrate after user approval: copy resource folder and sibling .meta, source folder to SourceAssets/ChildhoodIFurniture/CanisterVacuum, add CanisterVacuum case to ChildhoodIFurnitureArt.ModelPath (CHILDHOOD I scope). Keep the original root/collider; do not make a new physics object out of the hose.
