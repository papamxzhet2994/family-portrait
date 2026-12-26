# Childhood I – KenneyOpenBox
Original Blender-authored vintage household kraft-cardboard carton. The old zero-thickness shell is replaced by a folded 4.5 mm corrugated cardboard body with real cavity, two outward raised side flaps matching old silhouettes, two folded-down interior end panels, crushed creases and one faded packing-tape remnant. The paired closed carton shares kraft/liner material colors. No added content, labels or interactivity.

## Rebuild
```sh
python SourceAssets/ChildhoodIFurniture/KenneyOpenBox/paint.py Assets/_Game/Resources/ChildhoodIFurniture/KenneyOpenBox
blender -b -P SourceAssets/ChildhoodIFurniture/KenneyOpenBox/make.py -- Assets/_Game/Resources/ChildhoodIFurniture/KenneyOpenBox
python SourceAssets/ChildhoodIFurniture/KenneyOpenBox/import_metadata.py .
blender -b -P SourceAssets/ChildhoodIFurniture/KenneyOpenBox/verify.py -- "$PWD" "$PWD/Assets/_Game/Art/Environment/Childhood/Textures/Household.png" /tmp/fp-openbox-proof
```

Actual legacy/new FBX bounds preserve x ±.284531m, y ±.162589m, z 0–.43m. 2,928 triangles, one opaque renderer, normalized UVs/manifold topology, nine base probes and seven top-down open cavity probes, inner bottom .010m. 19 fixed Floor slots in 16 ordinary room templates; no added components, no authored contents/stack support references, no collider or gameplay addition. Actual matched Blender reimport renders; not Unity Play Mode.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
