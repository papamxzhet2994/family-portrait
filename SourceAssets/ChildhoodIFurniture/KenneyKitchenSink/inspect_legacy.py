import bpy,sys,collections
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=sys.argv[sys.argv.index('--')+1])
for o in bpy.context.scene.objects:
 if o.type!='MESH':continue
 vs=[o.matrix_world@v.co for v in o.data.vertices]
 print(o.name,len(vs),'bounds',[(min(p[i] for p in vs),max(p[i] for p in vs)) for i in range(3)])
 for m in o.data.materials:
  faces=[f for f in o.data.polygons if o.data.materials[f.material_index]==m]
  coords=[vs[i] for f in faces for i in f.vertices]
  if coords:print(m.name,len(faces),[(round(min(p[i] for p in coords),4),round(max(p[i] for p in coords),4)) for i in range(3)])
 print('extremal',sorted(set((round(v.x,3),round(v.y,3),round(v.z,3)) for v in vs),key=lambda p:-p[2])[:30])
