# KenneyLowBench — old wooden waiting bench

Visual-only FAMILY PORTRAIT CHILDHOOD I replacement. Three wide oak seat boards with softly worn rounded edges, four tapered splayed legs, deep aprons, mortise/drawbore pins and a structural H-stretcher. Individual wooden grains, irregular worn varnish, subtle knots, water marks, abrasion and dragged-object scratches. One mesh/material, 3920 triangles, 1536x1024 albedo and metallic/smoothness maps.

Legacy FBX reimport measured exact 0.987 x 0.517 x 0.470 m (Blender X length, Y depth, Z height), symmetric front/rear and long X axis. New FBX preserves exact dimensions/orientation. All three top planks remain flush at .470 m; six BVH ray hits confirm original books/diary/blanket placement at .471 can safely remain unchanged. No collider or interaction changes. Preview renders are Blender-only, not Unity.

## Rebuild
```powershell
$asset=Join-Path $PWD 'Assets/_Game/Resources/ChildhoodIFurniture/KenneyLowBench'
$source=Join-Path $PWD 'SourceAssets/ChildhoodIFurniture/KenneyLowBench'
blender -b -t 2 -P "$source/make.py" -- $asset
& "$source/metadata.ps1" -RepoRoot $PWD -Output $asset
blender -b -t 2 -P "$source/verify.py" -- $asset
```

Integrate after user approval: copy resource folder and sibling .meta, source folder to SourceAssets/ChildhoodIFurniture/KenneyLowBench, add one KenneyLowBench case to ChildhoodIFurnitureArt.ModelPath. Existing original collider, placement, root, seed and top-surface authored slots remain untouched.
