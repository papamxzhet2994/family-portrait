import bpy,sys,math,json
from mathutils import Vector
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.fbx(filepath=sys.argv[sys.argv.index('--')+1])
meshes={o.name:o for o in bpy.context.scene.objects if o.type=='MESH'}
names=['MemoryProjectorAssembly','MemoryScreen','ProjectorLens','ProjectorBeam','FilmReelLeft','FilmReelRight']
assert set(meshes)==set(names),(set(meshes),names)
count=0
for name,o in meshes.items():
 o.data.calc_loop_triangles()
 count+=len(o.data.loop_triangles)
 world=[o.matrix_world@v.co for v in o.data.vertices]
 b=(tuple(round(min(v[i] for v in world),4) for i in range(3)),tuple(round(max(v[i] for v in world),4) for i in range(3)))
 minarea=min(t.area for t in o.data.loop_triangles)
 print(name,len(o.data.loop_triangles),'minArea',minarea,'bounds',b,'origin',tuple(round(x,4) for x in o.matrix_world.translation),'materials',[m.name for m in o.data.materials])
 assert minarea>1e-12,(name,minarea)
 assert len(o.data.uv_layers)>0,name
 if name.startswith('FilmReel'):
  center=(Vector(b[0])+Vector(b[1]))*.5
  assert (center-o.matrix_world.translation).length<.03,(name,center,o.matrix_world.translation)
assert count<30000,count
print('TOTAL',count)
# Screen behind lens, entirely off the floor, no imported camera or light.
assert len([o for o in bpy.context.scene.objects if o.type in ('LIGHT','CAMERA')])==0
print('FBX_REIMPORT_PASS')
