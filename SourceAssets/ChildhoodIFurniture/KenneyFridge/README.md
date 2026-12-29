# KenneyFridge — original vintage household prop

Visual-only FAMILY PORTRAIT CHILDHOOD I replacement. Closed rounded cream enamel body and convex door, compressed rubber seal, rolled steel base, recessed grille, short rubber feet, chrome latch and unbranded metal badge. Subtle fading, wipes, grime and scratches are painted into the shared albedo atlas. Material uses a separate metallic/smoothness map. No stock or copyrighted assets were used.

## Rebuild
From the repository root, with Blender 5.2:
```powershell
$asset=Join-Path $PWD 'Assets/_Game/Resources/ChildhoodIFurniture/KenneyFridge'
$source=Join-Path $PWD 'SourceAssets/ChildhoodIFurniture/KenneyFridge'
blender -b -t 2 -P "$source/make.py" -- $asset
& "$source/metadata.ps1" -RepoRoot $PWD -Output $asset
blender -b -t 2 -P "$source/verify.py" -- $asset "$PWD/Assets/_Game/Art/Environment/Stage04/Kenney/KenneyFridge.fbx"
```

The output is one mesh and one material with 5852 triangles, 1536x1024 texture atlases. Blender coordinates +X width, +Y front, +Z up; export Unity Y-up. Model geometry is 0.804 x 0.546 x 1.720 m in Blender (width/depth/height); measured legacy geometry 0.803913 x 0.545790 x 1.720 m. Existing runtime fit to the original collider preserves the legacy placement; the prop has no new collision or behaviour. FBX reimport confirms one renderer material name, 5852 triangles, no degenerate triangles and finite UVs in [0,1]. These are Blender preview renders, not Unity gameplay captures.

The corresponding runtime upgrade is the KenneyFridge case in ChildhoodIFurnitureArt.ModelPath (existing original solid collider retained).
