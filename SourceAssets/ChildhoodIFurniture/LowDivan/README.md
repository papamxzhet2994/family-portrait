# LowDivan replacement — first-floor furniture

An original authored mesh in the silhouette and precise envelope of the existing
Stage04 divan (warm timber with faded sage upholstery). Uses two closed, individually
shaped seat cushions, two leaning padded backs, continuous piping, an exposed timber
apron, padded sides, and four tapered feet. Fabric weave, aged varnish grain, worn
edges and tangent-space relief are generated locally by the accompanying source.
No third-party source assets are used.

Authored axes: X width, Y depth (front +Y), Z vertical. Actual imported bounds in
Blender: (-.83, -.42, 0) to (.83, .41, .855) metres. Standard -Z/Y FBX export,
one mesh named AuthoredLowDivan and one URP material FP_LowDivan; no animation or
colliders are added. Existing placement/collision/room layout remain owned by the
original room instance.

Reproduce from repository root with Blender 4.3 and Python 3 (numpy/Pillow):

    DIR=Assets/_Game/Resources/ChildhoodIFurniture/LowDivan
    python SourceAssets/ChildhoodIFurniture/LowDivan/paint.py "$DIR"
    blender -b --python SourceAssets/ChildhoodIFurniture/LowDivan/build.py -- "$DIR"
    python SourceAssets/ChildhoodIFurniture/LowDivan/meta.py
    blender -b --python SourceAssets/ChildhoodIFurniture/LowDivan/verify.py -- "$PWD"

Actual FBX reimport: 4,266 vertices, 8,464 triangles, UV and outward-normal closed
topology; zero degenerate triangles, all edges incident to two faces. Material slot
and source footprint verified. Unity Play Mode not executed.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
