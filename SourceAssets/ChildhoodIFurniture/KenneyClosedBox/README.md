# KenneyClosedBox — CHILDHOOD I
Original worn kraft shipping carton with physically compressed side-wall folds, dark cut cardboard edges, asymmetric tucked top flaps and brown paper packing tape. Muted tan/aged brown palette coordinated with the open box. No added labels, logos or arbitrary clutter. One inert mesh and one opaque URP Lit atlas/material.

Reproduce from repository root with Python (Pillow + NumPy) and Blender 4.3:
```sh
out=Assets/_Game/Resources/ChildhoodIFurniture/KenneyClosedBox
python SourceAssets/ChildhoodIFurniture/KenneyClosedBox/paint.py "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/KenneyClosedBox/make.py -- "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/KenneyClosedBox/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-closedbox-proof
```

Actual legacy source is Z-up in Blender. Bounds (-.14368327,-.14368327,0) to (.14368327,.14368333,.380000025). Legacy top is NOT flat: left flap ends x=0 z=.38, right flap at x=0 z=.339431, both outer shoulders .298861. Thirty-six measured contacts: 27 grid samples across actual asymmetric top support and 9 underside probes. Original flat base and asymmetric roof preserved. 2,360 triangles, 7,080 UV loops, minimum area 8.29e-8m².

Fourteen existing model placements: twelve inert Floor decoration and two storage-paper/storage-stacks scaled 1.14 beneath existing parent BreakableTarget/Health/BoxCollider. The authored intact replacement must be installed as a child of the original model (which is the existing BreakableTarget intact reference), so destruction hides it with the original intact child and preserves existing broken CardboardScatter and collider behavior. No colliders, scripts or prefab edits included in these asset files.

Matched renders use actual legacy and authored FBX with identical lighting and elevated camera. Unity Play Mode not run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
