# Old enamel bucket (CHILDHOOD I)

Original game-ready empty utility pail. Legacy Stage04/Household/EnamelBucket.fbx and SourceAssets/Environment/Stage04/belongings.py lines 351-354 describe a tapered body and upright round-wire handle; no contents, graphics, separate grip or extra accessories. Preserve the exact old origin, bounding box, floor contact and XZ-plane bail. Thin continuous metal shell, rolled lip, stamped handle ears, rivet heads, muted sage enamel, localized bare steel chips and tarnish. Albedo + packed metallic/smoothness atlas, one mesh and material.

Legacy Blender AABB (-.1406224966,-.1355149299,-.0000000143) to (+.1406224966,+.1355150193,+.4129068851) m; origin (0,0,0). Existing six placements in storage-stacks (3), storage-paper (2), and exchange (1). Visual-only replacement prepared for Assets/_Game/Resources/ChildhoodIFurniture/EnamelBucket; no collider changes included in this package. Body-only collision may be evaluated separately. Blender 3/4 and pitch 52° renders are actual textured 3D geometry, not Unity captures.

Run:
```powershell
blender -b --factory-startup --threads 2 --python-exit-code 1 --python Source/make.py -- EnamelBucket
blender -b --factory-startup --threads 2 --python-exit-code 1 --python Source/verify.py -- EnamelBucket
./Source/metadata.ps1 -RepoRoot <repo> -Output <absolute resource folder>
```
