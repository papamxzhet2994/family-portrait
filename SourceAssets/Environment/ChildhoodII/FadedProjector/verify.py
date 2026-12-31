import bpy,sys,json,collections
from pathlib import Path
p=Path(sys.argv[sys.argv.index('--')+1]);bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(p/'FadedProjector.fbx'))
result={}
for o in bpy.context.scene.objects:
 if o.type!='MESH':continue
 m=o.data;m.calc_loop_triangles();co=[o.matrix_world@v.co for v in m.vertices]
 edges=collections.Counter(tuple(sorted((f.vertices[i],f.vertices[(i+1)%len(f.vertices)]))) for f in m.polygons for i in range(len(f.vertices)))
 result[o.name]={'verts':len(m.vertices),'tris':len(m.loop_triangles),'min':[min(v[i] for v in co) for i in range(3)],'max':[max(v[i] for v in co) for i in range(3)],'material':[x.name for x in m.materials],'degenerate':sum(t.area<1e-12 for t in m.loop_triangles),'min_triangle_area':min(t.area for t in m.loop_triangles),'edge_counts':dict(collections.Counter(edges.values())),'uv_ok':all(0<=a<=1 for v in m.uv_layers.active.data for a in v.uv)}
print(json.dumps(result,indent=2));(p/'import_audit.json').write_text(json.dumps(result,indent=2));assert len(result)==2