# Childhood I – BraidedRoundMat
Vintage hand-braided multi-color rag rug, preserving the original brick, sage, cream and brown family textile identity. One integral rounded-coil shell, subtly uneven textile tension, rolled border, actual broad geometric braid relief and painted crossed cloth plaits/threads. Original sRGB albedo (1024²), linear tangent space normal map (1024²), metallic/smoothness map (512²) with Unity default block compression and mipmaps. No imported light or collider.

## Rebuild
```sh
python SourceAssets/ChildhoodIFurniture/BraidedRoundMat/paint.py Assets/_Game/Resources/ChildhoodIFurniture/BraidedRoundMat
blender -b -P SourceAssets/ChildhoodIFurniture/BraidedRoundMat/make.py -- Assets/_Game/Resources/ChildhoodIFurniture/BraidedRoundMat
python SourceAssets/ChildhoodIFurniture/BraidedRoundMat/import_metadata.py .
blender -b -P SourceAssets/ChildhoodIFurniture/BraidedRoundMat/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-braidedmat-proof
```
Original envelope ±.645m / ±.638435m, flat floor support and original maximum .042070m retained. The cloth is low under rabbit/blocks at z=.025m, with a gentle localized weave fold under the original z=.035m toy variation slot. Actual transformed FBX sample gaps: train -0.88mm, robot -0.77mm, duck +2.77mm, sailboat +3.19mm, rabbit +1.27mm, blocks +2.79mm. The central tucked start independently preserves the nominal overall peak .042070m. 11,088 triangles, single mesh, finite UVs, no nonmanifold edges after exact weld, thirteen base probes. Existing 12 fixed Floor references in 9 ordinary room templates; no added components. Actual FBX reimport and matched renders with close-up; not Unity Play Mode.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
