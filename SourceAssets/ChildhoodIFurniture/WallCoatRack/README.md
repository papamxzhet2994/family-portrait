# WallCoatRack — CHILDHOOD I
Original shaped oak timber hat shelf, carved supporting corbels and five sculpted hooked cast-steel hangers on oval backplates with securing screws. Warm worn oak and tarnished hardware use a shared albedo/metallic-smoothness atlas, one mesh and one opaque URP Lit material.

Reproduce from repository root with Python (Pillow and NumPy) and Blender 4.3:
```sh
out=Assets/_Game/Resources/ChildhoodIFurniture/WallCoatRack
python SourceAssets/ChildhoodIFurniture/WallCoatRack/paint.py "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/WallCoatRack/make.py -- "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/WallCoatRack/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-rack-proof
```

The rack retains the five legacy hook centers and the original flat shelf at .2365m. Bounds in Blender Z-up (front +Y): (-.515,-.0355,.01) to (.515,.1995,.2365); the actual legacy and authored FBX reimport agree within 6e-9m. 7,284 triangles, 21,852 valid UV loops, minimum triangle area 1.12e-11m², 18 shelf support ray samples pass. Original fixed wall-decoration placements are hall-clock and hall-shoes; neither has a collider. No room prefabs or placement logic changed. Existing composition has no coat child prop to reposition.

Matched actual legacy/authored FBX renders use the same wall, lights and camera. Unity Play Mode not run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
