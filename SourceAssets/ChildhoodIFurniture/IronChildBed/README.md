# Childhood I — IronChildBed
Replacement visual for the Stage04 child bed. Negative Blender Y remains the tall headboard/pillow end. Rounded iron stiles and rails with turned brass finials, footboard, rolled-side frame and mattress slats, tailored padded ticking, separately shaped pillow and quilt with an asymmetrical turned-back hem and creased edge. The central quilt preserves the old 0.571 m prop support height. It does not add a collision shape, behavior or separate prop objects. The source asset is a single mesh with one explicit URP Lit material, custom RGB cloth/enamel/brass atlas, tangent normal and linear metallic/smoothness atlas. The original Stage04 visual and collider remain untouched; floor runtime decides where to use this visual.

From the repo root, using Python numpy/Pillow and Blender 4.3:
```bash
D=Assets/_Game/Resources/ChildhoodIFurniture/IronChildBed
S=SourceAssets/ChildhoodIFurniture/IronChildBed
python "$S/paint.py" "$D"
blender -b --python "$S/build.py" -- "$D"
python "$S/meta.py"
blender -b --python "$S/verify.py" -- "$PWD"
```
The archived 61a48e2 metadata templates provide stable import settings; UUID5 asset GUIDs are deterministic. No external image assets. Verification reimports both FBX files, checks local bounds to 0.25 mm, outward model normals, UV range, triangle area, material slot, closed edge incidence and existing central prop support height. Blender inspection is not Unity play testing.

[Основной визуальный референс проекта — Little Nightmares](../../../Docs/ArtDirection.md).
