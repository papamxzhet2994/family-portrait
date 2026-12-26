# DesktopMonitor — CHILDHOOD I
Original early-2000s household CRT. Molded ivory ABS case with tapered tube rear, true cut ventilation slots, profiled front bezel and separate convex blue-green nonemissive glass, tactile dark controls, rear connector recess and authentic molded swivel base. No arbitrary screen graphics, brands or emissive glow. Shared single opaque URP Lit atlas/material and one mesh. Intended to match the early-2000s pale ABS home-computer set.

Reproduce from repository root with Python (Pillow + NumPy) and Blender 4.3:
```sh
out=Assets/_Game/Resources/ChildhoodIFurniture/DesktopMonitor
python SourceAssets/ChildhoodIFurniture/DesktopMonitor/paint.py "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/DesktopMonitor/make.py -- "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/DesktopMonitor/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-monitor-proof
```

Actual legacy source is Z-up in Blender with screen facing +Y. Old bounds (-.260,-.299,0) to (.260,.28750008,.596), matched within 6e-8 m. Original desk-base footprint retained: all 144 authored vertices below .07m lie in the convex envelope of the actual old base mesh (max outward error 5.96e-8 m); 15 upward raycasts across its underside pass at z≈0. 7,362 triangles, 22,086 valid UV loops, minimum area 9.42e-10m². Two fixed Layer 9 non-collider Surface placements in sonya-stacks and sonya-window; no original prefab, child transform, behavior or collision edits.

The verify script renders the actual legacy and authored FBX with matching lighting and elevated camera. Unity Play Mode not run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
