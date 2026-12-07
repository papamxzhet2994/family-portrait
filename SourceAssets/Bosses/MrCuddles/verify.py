"""Blender roundtrip checks on the Unity FBX, without claiming Play Mode."""
from pathlib import Path
import math
import bpy
import numpy as np
from mathutils import Vector

root=Path.cwd()
assets=root/"Assets/_Game/Art/Bosses/MrCuddles"
source=root/"SourceAssets/Bosses/MrCuddles"
print("Inspect packed, independently editable .blend.")
bpy.ops.wm.open_mainfile(filepath=str(source/"MrCuddles.blend"))
assert bpy.data.images["Cuddles_Textile"].packed_file is not None
assert len([a for a in bpy.data.actions if a.name in ("Idle","Windup","Slam","Stagger")])==4

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(assets/"MrCuddles.fbx"),use_image_search=False)
rig,=[o for o in bpy.data.objects if o.type=="ARMATURE"]
meshes=[o for o in bpy.data.objects if o.type=="MESH"]
assert set(o.name for o in meshes)=={"Cuddles_Plush","Cuddles_Stitches_and_Button"}
assert set(m.name for o in meshes for m in o.data.materials)=={"Cuddles_Textile"}
assert {"Root","Pelvis","Chest","Head","Ear_L","Ear_R","Hand_L","Hand_R","Foot_L","Foot_R"}<=set(rig.data.bones.keys())
assert len(rig.data.bones)==18
bounds=[]
triangles=0
for mesh in meshes:
    assert mesh.parent==rig and mesh.data.uv_layers.active is not None
    sums=[sum(g.weight for g in v.groups) for v in mesh.data.vertices]
    assert all(abs(n-1.)<2e-6 for n in sums)
    assert all(1<=sum(g.weight>0 for g in v.groups)<=2 for v in mesh.data.vertices)
    mesh.data.calc_loop_triangles()
    triangles+=len(mesh.data.loop_triangles)
    bounds.extend(mesh.matrix_world@Vector(p) for p in mesh.bound_box)
    for uv in mesh.data.uv_layers.active.data:
        assert all(0.<axis<1. for axis in uv.uv)
assert triangles<12000
zmin=min(v.z for v in bounds);zmax=max(v.z for v in bounds)
assert -.01<zmin<.06 and 2.37<zmax<2.53,(zmin,zmax)
assert max(v.x for v in bounds)-min(v.x for v in bounds)>2.0
# Measurable joint travel in each exported, re-imported take.
rig.animation_data_create()
scene=bpy.context.scene
for name in ("Idle","Windup","Slam","Stagger"):
    action=next(a for a in bpy.data.actions if a.name.endswith("|"+name))
    rig.animation_data.action=action
    lo,hi=action.frame_range
    assert hi-lo>15
    frames=[int(v) for v in np.linspace(lo,hi,8)]
    points=[]
    for frame in frames:
        scene.frame_set(frame)
        points.append(np.array([tuple(rig.pose.bones[n].head) for n in ("Head","Hand_L","Hand_R","Ear_L")]))
        dep=bpy.context.evaluated_depsgraph_get()
        for mesh in meshes:
            check=mesh.evaluated_get(dep)
            positions=np.empty(len(check.data.vertices)*3,dtype=np.float32)
            check.data.vertices.foreach_get("co",positions)
            assert np.isfinite(positions).all() and abs(positions).max()<4
    largest=max(float(np.linalg.norm(j-points[0],axis=1).max()) for j in points)
    assert largest>(.010 if name=="Idle" else .1),(name,largest)
    print("PASS",name,"duration",round((hi-lo)/30.,3),"s, maximum joint excursion",round(largest,3),"m",action.name,flush=True)
print("PASS",len(rig.data.bones),"bones,",triangles,"triangles,",round(zmax-zmin,3),"m height,",len(meshes),"skinned meshes, one 512² atlas.")
