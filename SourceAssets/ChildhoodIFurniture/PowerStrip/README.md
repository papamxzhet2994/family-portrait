# Childhood I – PowerStrip
Original Blender-authored fictional household power strip: worn warm ivory molded casing, four brown inset sockets with actual recessed wells and pin cavities, subdued non-emissive red rocker, continuous dark cable with molded strain relief and compact plug within the original cord route. Intended solely as game-art, not a real electrical device. No added gameplay interactions, lights, colliders or effects.

## Rebuild
```sh
python SourceAssets/ChildhoodIFurniture/PowerStrip/paint.py Assets/_Game/Resources/ChildhoodIFurniture/PowerStrip
blender -b -P SourceAssets/ChildhoodIFurniture/PowerStrip/make.py -- Assets/_Game/Resources/ChildhoodIFurniture/PowerStrip
python SourceAssets/ChildhoodIFurniture/PowerStrip/import_metadata.py .
blender -b -P SourceAssets/ChildhoodIFurniture/PowerStrip/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-powerstrip-proof
```

Actual legacy/new FBX bounds preserve x -0.213492…0.04m, y -0.231650…0.1445m, z 0…0.042m. 6,840 tris, one opaque renderer, normalized UVs/manifold topology, seven base probes and eight real recessed socket cavity probes (z=.0185m). Cable follows the five measured legacy segment turns, with softened corners. Seven fixed ordinary Floor references in five room templates, plus two separate direct hazard renderer instances in televisions-single and televisions-twins. The new isolated Resources asset does not change authoring or the existing ChildhoodElectricalFault root/behavior; any hazard visual integration must preserve its root, shape bounds and exact gameplay. Matched Blender reimport renders; not Unity Play Mode.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
