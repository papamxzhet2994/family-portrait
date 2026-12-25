"""Reimport and compare actual FBX vertex bounds, UVs and closed topology."""
import bpy,sys,collections,math
from pathlib import Path
from mathutils import Vector
r=Path(sys.argv[sys.argv.index('--')+1])
def read(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path))
    v=[];tr=0;minarea=100;slots=[];meshes=[]
    for o in bpy.context.scene.objects:
        if o.type!='MESH':continue
        m=o.data;m.calc_loop_triangles()
        v.extend(o.matrix_world@x.co for x in m.vertices)
        tr+=len(m.loop_triangles);minarea=min(minarea,min(x.area for x in m.loop_triangles))
        assert m.uv_layers.active is not None
        assert all(math.isfinite(a) for uv in m.uv_layers.active.data for a in uv.uv)
        slots.extend(x.name for x in m.materials)
        meshes.append(o)
    assert v
    lo=[min(x[i] for x in v) for i in range(3)];hi=[max(x[i] for x in v) for i in range(3)]
    return lo,hi,tr,minarea,slots,meshes
old=read(r/'Assets/_Game/Art/Environment/Stage04/Furniture/IronChildBed.fbx')
new=read(r/'Assets/_Game/Resources/ChildhoodIFurniture/IronChildBed/Model.fbx')
for a,b in zip(old[:2],new[:2]):
    assert all(abs(x-y)<.00025 for x,y in zip(a,b)),(a,b)
assert len(new[-1])==1 and new[4]==['FP_IronChildBed']
assert new[3]>=1e-12
m=new[-1][0].data
assert all(v.normal.length>.9 for v in m.vertices)
incidence=collections.Counter()
for f in m.polygons:
    for ek in f.edge_keys:incidence[tuple(sorted(ek))]+=1
assert all(k==2 for k in incidence.values()),collections.Counter(incidence.values())
assert all(0<=a<=1 for uv in m.uv_layers.active.data for a in uv.uv)
assert new[2]<16000
print('VERIFIED old bounds',old[:2],'new bounds',new[:2], 'triangles',new[2], 'minimum area',new[3], 'material slot',new[4], 'edge incidence',collections.Counter(incidence.values()))
# Verify hairbow support at central bed surface, not a raised blanket mound.
o=new[-1][0]; M=o.matrix_world.inverted()
for y in (-.17,0,.17):
    for x in (-.06,0,.06):
        hit, p, *_=o.ray_cast(M@Vector((x,y,1.1)),M.to_3x3()@Vector((0,0,-1)))
        assert hit
        z=(o.matrix_world@p).z
        assert .567<=z<=.575,(x,y,z)
        print("surface",x,y,z)
