# CHILDHOOD I: Tape boombox

A portable domestic cassette stereo with molded dark ABS case and satin metallic-plastic front housing, rounded profiles, twin annular speaker surrounds and actual physical grille ribs/slots over recessed speaker mesh, analog radio tuner, cassette compartment with tinted window showing the reels, individual transport controls, and a continuous shaped carry handle with true grip opening. Worn but functional household character. Original +Y-front Z-up Blender orientation and exact legacy bounds (-.315,-.089,.012)..(.315,.130,.4471190273761749). Existing room placement and any parent collider unmodified.

Rebuild and verify from repository root:
```sh
A="$PWD/Assets/_Game/Resources/ChildhoodIFurniture/TapeBoombox"
python SourceAssets/ChildhoodIFurniture/TapeBoombox/paint.py "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/TapeBoombox/make.py -- "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/TapeBoombox/verify.py -- "$A/Model.fbx"
```
Actual reimport: 10856 tris, one normalized UV atlas/material, 0 zero-area triangles, 0 nonmanifold edges after 0.1 micrometer weld, 9 exact base ray supports, 6 rays through grille slots, 3 unobstructed grip opening rays. Unity runtime not executed.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
