# CHILDHOOD I: Schoolbooks

Five upright worn clothbound schoolbooks rather than a horizontal stack, preserving the actual legacy geometry including one leaning slate-blue book, four upright volumes of differing heights/depths, and original color sequence. Separate rounded cover boards, real layered paper blocks and arched bound spines, individual understated Russian generic subjects (География, Русский язык, Чтение, История, Математика), restrained wear and original non-copied cover design. Exact original Blender +Y-front Z-up AABB (-.1592769026756,-.1000459119678,0)..(.1592769026756,.1000459417701,.2200000137091). Existing placement/behavior/colliders unchanged.

15 serialized ordinary instances in 14 rooms: 4 bench Surface (-.2,.471,-.015); 4 toy-table variant Surface (.57,.753,-.13); 5 reading shelf Surface (-.19,.89,.05); 2 Floor at photo-event and sonya-stacks. No added model-local components in any. Adjacent props are separate sibling surface locations; original editor compositions do not stack other props atop these books.

Rebuild and verify from repository root:
```sh
A="$PWD/Assets/_Game/Resources/ChildhoodIFurniture/KenneySchoolbooks"
python SourceAssets/ChildhoodIFurniture/KenneySchoolbooks/paint.py "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/KenneySchoolbooks/make.py -- "$A"
blender -b -P SourceAssets/ChildhoodIFurniture/KenneySchoolbooks/verify.py -- "$A/Model.fbx"
```
Actual reimport: 5160 tris, 20 closed components, one normalized UV atlas/material, 0 zero-area triangles, 0 nonmanifold edges after 0.1 micrometer weld, 16 upright board base contact rays at z0 and 2 leaning contacts .000196 m, 16 top board rays within .00017 m of original heights; 8 page top rays physically inset about 2mm. Unity runtime not executed.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
