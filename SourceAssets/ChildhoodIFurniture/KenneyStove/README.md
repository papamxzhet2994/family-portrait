# KenneyStove — original vintage household stove

Visual-only replacement for FAMILY PORTRAIT CHILDHOOD I: cream enamel matching the approved refrigerator, a closed oven door with dark glass/rounded gasket and metal handle, lower storage drawer, six decades-style construction with five selectors and four separate cast-iron gas burners/grates. V2 original hand-painted weathered texture: broken baked-on carbon arcs around four individual burners, local grease, chipped enamel and oxidized corners, an almost-black oven pane with a separate silver frame, one URP Lit material.

The legacy FBX was reimported before fabrication: dimensions 0.8504444 x 0.890 x 0.890 m (Blender X width, Y depth, Z height), legacy front is Blender +Y (oven handle at Y=+.445; source adapter Mesh.face maps OBJ coords to (-x,-z,y)). The new FBX preserves the same AABB and direction. Exact .89 m grate elevation matches SoupPot authored placement; no collider or logic changes. 11268 triangles, one mesh/material, 1536x1024 albedo and metallic/smoothness atlases. Blender previews are model renders, not Unity gameplay.

## Rebuild
```powershell
$asset=Join-Path $PWD 'Assets/_Game/Resources/ChildhoodIFurniture/KenneyStove'
$source=Join-Path $PWD 'SourceAssets/ChildhoodIFurniture/KenneyStove'
blender -b -t 2 -P "$source/make.py" -- $asset
& "$source/metadata.ps1" -RepoRoot $PWD -Output $asset
blender -b -t 2 -P "$source/verify.py" -- $asset
```

Integrate only after approval: copy resource folder and sibling .meta, source folder to SourceAssets/ChildhoodIFurniture/KenneyStove, add one KenneyStove case to ChildhoodIFurnitureArt.ModelPath. Existing original collider, placement, root, seed and tableware logic remain untouched.
