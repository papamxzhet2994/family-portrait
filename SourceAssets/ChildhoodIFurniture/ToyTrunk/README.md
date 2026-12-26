# Childhood I — ToyTrunk
Original Blender 4.3 geometry and UVs for hinged, green-painted domestic toy storage: carved plinth, wood joinery, inset panels, aged two-tone grain, riveted straps, rounded cast-metal bail and real hinge knuckles. The opened model has the same body, a visibly hinged lid, recessed inner cavity and a few small toy blocks. No added game behavior.

The closed and open FBX have the corresponding legacy dimensions and the closed lid retains the original .4925m surface. A shared, original 2048×1024 color and metallic/smoothness atlas keeps a single material slot on each model. The exported models are collider-free; the existing room prefabs own their authoritative colliders and interactions.

Source generation (from repository root, Python with numpy/Pillow and Blender 4.3):
```sh
D="$PWD/Assets/_Game/Resources/ChildhoodIFurniture/ToyTrunk"
S="$PWD/SourceAssets/ChildhoodIFurniture/ToyTrunk"
python "$S/paint.py" "$D"
blender -b -P "$S/make.py" -- "$D"
blender -b -P "$S/verify.py" -- "$D"
blender -b -P "$S/render.py" -- "$D/Model.fbx" "$D/TrunkAlbedo.png" "$D/TrunkSurface.png" trunk-preview.png
```

Actual FBX reimport: 11,684/12,496 triangles respectively, no degenerate triangles at 1e-12 m² threshold, no non-manifold edges after 0.1µm vertex welding, one remapped URP material, valid UVs, envelope matches within 2µm. Closed top nine contact probes preserve .4925m. Open cavity floor measures .116m and model no longer supports closed-lid surface decorations. Unity rendering/gameplay validation is separate.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
