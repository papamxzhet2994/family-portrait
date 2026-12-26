# PendulumClock — CHILDHOOD I
Original vintage walnut domestic wall clock, carved case crown/base and side stiles, raised brass dial bezel, aged printed clock numerals/ticks, dark metal hands at the legacy stopped-time appearance, static tilted brass pendulum in recessed case behind subtle clear pane. This set has one mesh and two explicit URP materials: textured walnut/brass/enamel atlas and transparent nonemissive glass. No new animation or interactions.

Reproduce from repository root with Python (Pillow + NumPy) and Blender 4.3:
```sh
out=Assets/_Game/Resources/ChildhoodIFurniture/PendulumClock
python SourceAssets/ChildhoodIFurniture/PendulumClock/paint.py "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/PendulumClock/make.py -- "$out"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/PendulumClock/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-clock-proof
```

Actual legacy source is Z-up in Blender with face +Y. Old bounds (-.116,.0005,.002) to (.116,.179,.564), reimported new within 4.5e-8m. Five back-contact probes on actual old and new FBX all hit original .0005m wall gap. 4,962 triangles, 14,886 valid UV loops, minimum area 5.47e-8m². Original FBX has one static mesh and importer importAnimation=0; one fixed Layer 9 WallDecoration instance in hall-clock without added components or collider. Original wall attachment, stopped pendulum and room behavior preserved.

The verify script renders actual legacy and authored FBX with matching wall, lighting and elevated camera. Unity Play Mode not run.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
