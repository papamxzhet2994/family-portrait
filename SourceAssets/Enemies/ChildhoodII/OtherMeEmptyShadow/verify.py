import bpy,json,math
from pathlib import Path
from mathutils import Vector,Matrix
p=Path(__file__).parent
d=json.loads((p/'legacy_geometry.json').read_text())
M=Matrix(((1,0,0),(0,0,-1),(0,1,0)))
B={x['name']:M@Vector(x['world']) for x in d['bones']}
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.fbx(filepath=str(p/'OtherMe_ShadowTextile_V7c.fbx'))
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
assert set(b.name for b in rig.data.bones)==set(B)
bone_error={}
for b in rig.data.bones:
 actual=rig.matrix_world@b.head_local;bone_error[b.name]=(actual-B[b.name]).length
 assert bone_error[b.name]<.0001,(b.name,actual,B[b.name],bone_error[b.name])
expected={x['name']:x['parent'] for x in d['bones']}
for b in rig.data.bones:
 assert (b.parent.name if b.parent else 'root')==expected[b.name],b.name
meshes={}
for ob in bpy.context.scene.objects:
 if ob.type!='MESH':continue
 ob.data.calc_loop_triangles()
 bad=[v.index for v in ob.data.vertices if abs(sum(g.weight for g in v.groups)-1)>.0001 or len([g for g in v.groups if g.weight>0])>4]
 assert not bad,(ob.name,bad[:10])
 assert len(ob.data.uv_layers)>0
 assert all(g.name in B for g in ob.vertex_groups)
 meshes[ob.name]={'vertices':len(ob.data.vertices),'triangles':len(ob.data.loop_triangles),'uv':[x.name for x in ob.data.uv_layers],'weighted':len(ob.data.vertices),'max_influences':max(len([g for g in v.groups if g.weight>0]) for v in ob.data.vertices),'max_sum_error':max(abs(sum(g.weight for g in v.groups)-1) for v in ob.data.vertices),'slots':[m.name for m in ob.data.materials]}
assert len(meshes)==4
report={'bones':len(B),'max_world_joint_error_m':max(bone_error.values()),'bone_errors':bone_error,'meshes':meshes}
(p/'import_audit.json').write_text(json.dumps(report,indent=2))
print('FBX reimport PASS',json.dumps(report))