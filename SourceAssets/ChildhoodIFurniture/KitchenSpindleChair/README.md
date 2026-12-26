# Kitchen spindle chair

Original model geometry has been replaced with a carved, bowed wooden chair: saddle seat, turned tapered legs, side and front/rear stretchers, curved outer posts, three individually turned back spindles and bowed crest rail. Aged wood grain is original procedural art, using an atlas with warm golden seat/crest, dark stained structure, darker joinery. The texture and normal are baked PNG assets. No scene lighting is baked into the textures.

From project root, run `python SourceAssets/ChildhoodIFurniture/KitchenSpindleChair/wood_texture.py` (Pillow and NumPy), then `blender -b -P SourceAssets/ChildhoodIFurniture/KitchenSpindleChair/make_chair.py` (Blender 4.x). Output is the Resources subfolder `KitchenSpindleChair`, where Unity import metadata retains fixed GUIDs and explicitly binds the one URP material.

Blender Z-up envelope [-.215,-.225,0]–[.215,.210,.9112457], front +Y, standard -Z/Y FBX export. No colliders or animation, existing gameplay collision and placement stay with the original instance. One render mesh, 7,004 triangles. Blender FBX reimport checked bounds, UVs, face areas, manifold shell edges, and material GUID references. Unity Play Mode not verified by this generator.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
