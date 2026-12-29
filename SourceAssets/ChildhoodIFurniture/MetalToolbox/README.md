# MetalToolbox — original old metal workshop chest

Visual-only FAMILY PORTRAIT CHILDHOOD I replacement. Closed pressed green painted sheet steel chest with separate charcoal crowned lid, real rolled seam, stamped reinforcement ribs and rear hinges, two aged brass/steel catches and raised metal handle with worn black grip. Original asymmetric paint wear, oxide chips, local steel scratch and abrasion, no loose decorative clutter. One mesh/material, 5764 triangles, 1536x1024 albedo and metallic/smoothness maps.

Exact legacy asymmetric AABB is X [-.2305,.2305], Y [-.108999967575,.131500035524], Z [.000999985728,.258363753557] in Blender (long X, front +Y, up Z); pivot zero. Original closed type and front latches preserved. Storage-stacks/exchange use this as a Corner solid obstacle; no authored items placed on this lid. No open state, new physics, animation or scripts. Existing collider, named root, placement/rotation and mechanics remain unchanged. Two authentic Blender model previews, not Unity.

## Rebuild
```powershell
$asset=Join-Path $PWD 'Assets/_Game/Resources/ChildhoodIFurniture/MetalToolbox'
$source=Join-Path $PWD 'SourceAssets/ChildhoodIFurniture/MetalToolbox'
blender -b -t 2 -P "$source/make.py" -- $asset
& "$source/metadata.ps1" -RepoRoot $PWD -Output $asset
blender -b -t 2 -P "$source/verify.py" -- $asset
```

Integrate after user approval: copy resource folder and sibling .meta, source folder to SourceAssets/ChildhoodIFurniture/MetalToolbox, add one MetalToolbox case to ChildhoodIFurnitureArt.ModelPath (CHILDHOOD I scope). Keep original root/collider.
