import bpy,sys,json,collections
from pathlib import Path
from mathutils import Vector
p=Path(sys.argv[sys.argv.index('--')+1]);report=json.loads((p/'model_audit.json').read_text());result={}
for label,rows in report.items():
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(p/(label+'.fbx')))
 meshes=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(meshes)==5;result[label]=[]
 for row in rows:
  o=next(x for x in meshes if x.name==row['name']);m=o.data;m.calc_loop_triangles();co=[o.matrix_world@v.co for v in m.vertices]
  lo=[min(v[i] for v in co)for i in range(3)];hi=[max(v[i] for v in co)for i in range(3)]
  pivot=list(o.matrix_world.translation);delta=(Vector(pivot)-Vector(row['local_position_blender'])).length
  edges=collections.Counter(tuple(sorted((f.vertices[i],f.vertices[(i+1)%len(f.vertices)]))) for f in m.polygons for i in range(len(f.vertices)))
  deg=sum(t.area<1e-12 for t in m.loop_triangles);uv=all(0<=a<=1 for v in m.uv_layers.active.data for a in v.uv)
  assert all(abs(a-b)<.00025 for a,b in zip(lo,row['min_blender'])) and all(abs(a-b)<.00025 for a,b in zip(hi,row['max_blender'])) and delta<.00025
  assert len(m.loop_triangles)==row['triangles'] and uv and all(n==2 for n in edges.values()) and deg==0,(label,row['name'],deg,dict(collections.Counter(edges.values())))
  result[label].append({'name':o.name,'tris':len(m.loop_triangles),'pivot_delta_m':delta,'bounds_min':lo,'bounds_max':hi,'uv_ok':uv,'degenerate':deg,'manifold':True,'materials':[x.name for x in m.materials]})
print(json.dumps(result,indent=2));(p/'import_audit.json').write_text(json.dumps(result,indent=2));print('PASS: 10 parts, all pivots, all UVs and closed topology')