# Sideboard | CHILDHOOD I
Original art, authored in Blender. Based on the existing mid-century three-drawer/one-door sideboard footprint, with rounded plinth, turned splayed feet, figured walnut veneer, physically routed drawer and arched door panels, and small cast pulls. All surfaces modeled and UV-mapped; matching albedo + metallic/smoothness atlas, one mesh/material. No decorative junk or baked lighting. Original collider stays in source room prefabs, replacement has no collider. No change to room placement or interaction state.

The asset is in Blender coordinates Z up / +Y front, at meters. Legacy exact expected bounds: x [-.770,+.770], y [-.270,+.310281], z [0,.9655], preserving the full level top and floor contact. Export axis_forward=-Z, axis_up=Y. Verify script reimports both actual FBXs, checks all bounds, nondegenerate triangles, UVs and existing tabletop Music anchor raycasts, and renders both with the same elevated camera / lights.

Regenerate from repository root:
```sh
OUT="$PWD/Assets/_Game/Resources/ChildhoodIFurniture/Sideboard"
SRC=SourceAssets/ChildhoodIFurniture/Sideboard
python "$SRC/paint.py" "$OUT"
blender -b -P "$SRC/make.py" -- "$OUT"
blender -b -P "$SRC/verify.py" -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-sideboard-proof
```
Original Stage04 model and room prefabs are unchanged.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
