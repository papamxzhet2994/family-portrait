# SplitPhotoFrame — CHILDHOOD I
Original distressed split-photo wall decoration rebuilt as two offset, profiled walnut L-shaped rail sections. Each old asymmetrical section has its original X/Z silhouette and original rear/front Y offset. Aged woodgrain follows each rail, with subtle darker grooves and exposed endgrain at the broken corners. The original photograph is **the existing four-figure silhouette art in Childhood/Textures/Household.png**, not the V4 portrait. Both actual torn paper fragments retain the exact old affine UV mapping, preserving the existing four figures and image orientation; old raised crack bar replaced by a 2.9–3.8 mm true paper split exposing darker fiber backing along the old path. No new faces, reflective overlay, collider or runtime logic.

From repository root:

```sh
python SourceAssets/ChildhoodIFurniture/SplitPhotoFrame/paint.py
blender -b -P SourceAssets/ChildhoodIFurniture/SplitPhotoFrame/make.py
python SourceAssets/ChildhoodIFurniture/SplitPhotoFrame/metadata.py
blender -b -P SourceAssets/ChildhoodIFurniture/SplitPhotoFrame/verify.py
```

Matched before/after `render.py` imports the actual legacy/new FBX with identical Blender camera/light. Native Unity run not performed. Original Household texture GUID 234e3be5998a6da458943e7adc84abdf is referenced by explicit new matte print material.

Audit:
- 396 triangles, five closed manifold welded components, two explicitly remapped URP materials, one non-degenerate UV atlas; no zero-area geometric or UV triangles.
- Exact legacy global X [-.215,.238] m, Y [0,.069] m, Z [0,.396] m. Both original L rail component bounds independently preserved; rear y=0/.001 and fronts .058/.069 unchanged. Four actual rear mount rays.
- Exact original photo UV mapping U [.1337890625,.240234375], V [.3837890625,.490234375], +Y facing, print plane Y=.053. Four measured split-ray positions expose recess Y=.051, seven portrait rays hit original print plane.
- Legacy source GUID 11dd27a67f3e4d5fbeab4cf8f4dd30e7 used in 6 eligible nonboss instances: photo-event (1), curse-faded-mirror (1), wardrobes (1), lost-corner (1), photographs-wall (2). Additional six boss-arena uses (mr-cuddles/no-signal/dinner each 2) left untouched by runtime exclusion.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
