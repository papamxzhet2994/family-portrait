# CHILDHOOD I: Film camera

A compact 35 mm rangefinder with die-cast tapered edges, black pebbled leatherette, aged champagne metal cap, stepped lens barrel with individually modeled focusing knurls, convex coated optical glass, recessed viewfinder apertures, winding/release hardware and Cyrillic maker badge. Original +Y-front Z-up Blender orientation and exact legacy bounds (-.073,-.023,0)..(.073,.063,.113). Existing placements unchanged (render-only substitution).

Rebuild and verify from repository root:
```sh
A="$PWD/Assets/_Game/Resources/ChildhoodIFurniture/FilmCamera"
python SourceAssets/ChildhoodIFurniture/FilmCamera/paint.py "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/FilmCamera/make.py -- "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/FilmCamera/verify.py -- "$A/Model.fbx"
```
Actual reimport: 7882 triangles, finite normalized UV atlas, unique URP Lit material, zero degenerate triangles, zero nonmanifold edges after 0.1 micrometer weld, 9 exact flat base ray contacts and five convex lens surface rays. Unity runtime not executed.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
