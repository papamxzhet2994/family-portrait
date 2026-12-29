import bpy,sys,collections
from pathlib import Path
p=Path(sys.argv[sys.argv.index('--')+1])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(p/'Model.fbx'))
meshes=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(meshes)==1
o=meshes[0];m=o.data;m.calc_loop_triangles()
coords=[o.matrix_world@v.co for v in m.vertices]
lo=[min(c[i] for c in coords) for i in range(3)];hi=[max(c[i] for c in coords) for i in range(3)]
dims=[hi[i]-lo[i] for i in range(3)];print('bounds',lo,hi,'dimensions',dims)
assert all(abs(a-b)<.00025 for a,b in zip(dims,(.350180596,.398734301,1.08)))
assert abs(lo[2])<.00025
print('mesh',len(m.vertices),'triangles',len(m.loop_triangles),'material',o.active_material.name,'min area',min(t.area for t in m.loop_triangles))
assert len(m.materials)==1
assert min(t.area for t in m.loop_triangles)>1e-10
for v in m.uv_layers.active.data:assert all(0<=a<=1 for a in v.uv)
edges=collections.Counter(tuple(sorted((f.vertices[i],f.vertices[(i+1)%len(f.vertices)]))) for f in m.polygons for i in range(len(f.vertices)))
print('edge incidence',collections.Counter(edges.values()))
assert all(n==2 for n in edges.values())
pot=[c for c in coords if c.z<.360]
print('base footprint',[(min(c[i] for c in pot),max(c[i] for c in pot)) for i in range(3)])
print('PASS')
