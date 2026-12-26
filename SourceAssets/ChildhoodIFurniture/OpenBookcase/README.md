# CHILDHOOD I: Open bookcase
Bespoke Blender-authored household bookcase, built from solid fitted side
panels, four open shelves, a real boarded back, eased edge molding, a stepped
cornice with a bowed front fascia, routed timber supports, curved bracket feet,
and a recessed arched base apron. The
directional veneers have separate original grain, slight wear and a packed
URP metallic/smoothness map. A restrained worn apartment palette keeps the
shelves readable without adding any extra books, toys or miscellaneous props.

Rebuild from repository root with Blender 4.3:
```sh
python SourceAssets/ChildhoodIFurniture/OpenBookcase/paint.py Assets/_Game/Resources/ChildhoodIFurniture/OpenBookcase
blender -b -P SourceAssets/ChildhoodIFurniture/OpenBookcase/make.py -- "$PWD/Assets/_Game/Resources/ChildhoodIFurniture/OpenBookcase"
blender -b -P SourceAssets/ChildhoodIFurniture/OpenBookcase/verify.py -- "$PWD/Assets/_Game/Resources/ChildhoodIFurniture/OpenBookcase/Model.fbx"
```

Source coordinates: Z-up, +Y front; standard Blender FBX -Z forward/Y up for import.
The exact legacy AABB is min (-.5035, -.1635, 0), max (.5035, .160, 1.804) metres.
The horizontal shelf planes remain .099, .484, .894, 1.334, and 1.804 m; the
existing CanningJars center anchor in storage compositions remains .897 m,
3 mm above the middle shelf. No original prefab or collision is altered by
this art asset. The runtime installer retains the old collision and instance
transform (toys-corner, exchange, storage-stacks open-bookcase placements).

FBX repeat-import validation: 6,740 triangles, one material/remap, one valid
UV layer, zero degenerate triangles and zero non-manifold edges after an
exact-position weld, and 45 central shelf/top support probes on five planes.
These are Blender geometry checks, not a Unity Play Mode result.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
