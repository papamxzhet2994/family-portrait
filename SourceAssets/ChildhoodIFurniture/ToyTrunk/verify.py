"""Re-import and verify exported game meshes using Blender 4.3."""
import bpy, sys, math, bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from pathlib import Path
root=Path(sys.argv[sys.argv.index('--')+1])
for filename,target in [('Model.fbx',(-.445,-.26,.005,.445,.3022812,.4925)),('Open.fbx',(-.445,-.26672217,.005,.445,.3022812,.92829955))]:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(root/filename))
    objs=[o for o in bpy.context.scene.objects if o.type=='MESH']
    assert len(objs)==1
    o=objs[0];m=o.data;m.calc_loop_triangles()
    vs=[o.matrix_world@v.co for v in m.vertices]
    bbox=tuple(min(v[i] for v in vs) for i in range(3))+tuple(max(v[i] for v in vs) for i in range(3))
    assert max(abs(a-b) for a,b in zip(bbox,target))<2e-6,(filename,bbox,target)
    assert len(m.materials)==1 and m.materials[0].name=='FPR_ToyTrunk'
    assert all(t.area>1e-12 for t in m.loop_triangles)
    assert m.uv_layers.active and all(math.isfinite(x) and 0<=x<=1 for uv in m.uv_layers.active.data for x in uv.uv)
    tree=BVHTree.FromPolygons(vs,[tuple(t.vertices) for t in m.loop_triangles],all_triangles=True)
    contact=[]
    for x in (-.20,0,.22):
        for y in (-.012,0,.06):
            p,*_=tree.ray_cast(Vector((x,y,.56)),Vector((0,0,-1)),1)
            assert p is not None
            contact.append(p.z)
    if filename=='Model.fbx':
        assert max(abs(z-.4925) for z in contact)<.001,contact
    else:
        p,*_=tree.ray_cast(Vector((0,.12,.43)),Vector((0,0,-1)),1)
        assert p is not None and .04<p.z<.20,p
    bm=bmesh.new();bm.from_mesh(m);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=1e-7)
    bad=sum(not e.is_manifold for e in bm.edges);bm.free()
    print(filename,'bounds',bbox,'triangles',len(m.loop_triangles),'min area',min(t.area for t in m.loop_triangles),'contact z', contact,'nonmanifold edges after welding',bad)
