# Tall wardrobe / stash — authored furniture states

Original FAMILY PORTRAIT household furniture geometry, carved dark-oak cabinet, figured veneer side and cathedral door panels, profiled crown/apron, bracket feet, real relief bronze pulls and visible hinge barrels. Both closed and used-stash states are produced from the same deterministic pieces and share one handcrafted 2048×1024 albedo and metallic/smoothness atlas, one URP Lit material, one mesh per state. Open state rotates the actual right (+X) leaf around the same hinge location; old empty sage tin and folded brown/ivory fabric remain on the existing shelves. No colliders, scripts, pickup objects or gameplay logic are supplied by these FBXs.

## Rebuild

From the repository root:

```sh
export ASSET="$PWD/Assets/_Game/Resources/ChildhoodIFurniture/TallWardrobe"
python SourceAssets/ChildhoodIFurniture/TallWardrobe/paint.py "$ASSET"
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/TallWardrobe/make.py -- "$ASSET" Model
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/TallWardrobe/make.py -- "$ASSET" Open
blender -b -t 2 -P SourceAssets/ChildhoodIFurniture/TallWardrobe/verify.py -- "$ASSET"
```

Renderer basis: Blender +X width, +Y front, +Z up. Legacy closed AABB (-.75, -.319999665, 0) to (.75, .388281345, 2.109999895); open extends only front bound to .934243679. The new closed/open FBX preserve both old measured AABBs within 1 μm; shelf surfaces remain .5245 m and 1.0475 m. Geometry is 9,600 / 11,680 triangles; valid finite UVs, no degeneracies, nonmanifold edges zero after seam welding. Both FBXs reference FPR_TallWardrobe. New open leaf angle 65.972° is calibrated to original reach; it remains a visual-only replacement, never fit to the closed collider. `WardrobeStash` interaction, consumed-state and healing logic remain owned by existing runtime code; original nested prefab and serial colliders unchanged.

Original model used in 3 existing CHILDHOOD I placements (`hall-clock`, `storage-stacks`, `wardrobes`), none in boss arenas. Matched proof renders use fixed light and camera in `render.py`. Actual Blender re-import verified; native Unity Play Mode not executed in this environment.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
