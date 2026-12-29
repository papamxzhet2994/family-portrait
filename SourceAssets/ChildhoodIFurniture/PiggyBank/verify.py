import bpy,sys,collections,json,bmesh
from pathlib import Path
from mathutils import Vector
p=Path(sys.argv[sys.argv.index('--')+1]);stats={}
def interval(points):
    return [[min(c[i] for c in points) for i in range(3)],[max(c[i] for c in points) for i in range(3)]]
table=None;bank=None
for name,count in [('Intact',2),('Broken',2),('Fracture',12)]:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(p/(name+'.fbx')))
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(meshes)==count
    stats[name]={}
    allcoords=[]
    for o in meshes:
        m=o.data;m.calc_loop_triangles()
        coords=[o.matrix_world@v.co for v in m.vertices];allcoords+=coords
        lo,hi=interval(coords);dims=[b-a for a,b in zip(lo,hi)]
        assert len(m.materials)==1
        assert min(t.area for t in m.loop_triangles)>1e-10
        assert all(0<=a<=1 for v in m.uv_layers.active.data for a in v.uv)
        edges=collections.Counter(tuple(sorted((f.vertices[i],f.vertices[(i+1)%len(f.vertices)]))) for f in m.polygons for i in range(len(f.vertices)))
        assert all(n==2 for n in edges.values()),(name,o.name,collections.Counter(edges.values()))
        bm=bmesh.new();bm.from_mesh(m);bad=sum(not v.is_manifold for v in bm.verts);bm.free()
        assert bad==0,(name,o.name,bad)
        if o.name=='Table':
            assert all(abs(a-b)<.00025 for a,b in zip(dims,(.490,.409,.467)))
            if table is None:table=sorted(tuple(round(x,6) for x in c) for c in coords)
            else:assert table==sorted(tuple(round(x,6) for x in c) for c in coords)
        if o.name=='PiggyBank':bank=interval(coords)
        if name=='Fracture':
            assert o.name.startswith('Shard_')
            # Raw mesh coordinates center around each fragment's own centroid.
            mean=sum((v.co for v in m.vertices),Vector())/len(m.vertices)
            assert mean.length<.0005,(o.name,mean)
        stats[name][o.name]={'bounds':[lo,hi],'dimensions':dims,'mesh_center':list(o.matrix_world.translation),'triangles':len(m.loop_triangles),'vertices':len(m.vertices)}
        print(name,o.name,'tris',len(m.loop_triangles),'dimensions',tuple(round(x,4) for x in dims),'pivot',tuple(round(c,4) for c in o.matrix_world.translation),'PASS')
    if name=='Fracture':
        assert all(abs(a-b)<.00025 for x,y in zip(interval(allcoords),bank) for a,b in zip(x,y)),(interval(allcoords),bank)
(p.parent.parent/'Source'/'import_audit.json').write_text(json.dumps(stats,indent=2))
print('ALL 16 MESHES PASS; identical tables, assembled fragments exact source bounds')
