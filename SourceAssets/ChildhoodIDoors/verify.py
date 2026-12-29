import bpy,sys,collections,json
from pathlib import Path
p=Path(sys.argv[sys.argv.index('--')+1])
bounds={
'Leaf': ((-1.582,-.0415,.015),(.018,.175,2.521)),
'LeafCut': ((-1.583,-.0425,.015),(-.005,.086,.467)),
'Frame': ((-.94,-.165,-.001),(.94,.22,2.626)),
'FrameCut': ((-.922,-.18,0),(.922,.18,.484))}
allstats={}
for kind in ['Ordinary','Boss','Shop','Treasure']:
    for name,(expectedLo,expectedHi) in bounds.items():
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=str(p/kind/(name+'.fbx')))
        meshes=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(meshes)==1
        o=meshes[0];m=o.data;m.calc_loop_triangles()
        coords=[o.matrix_world@v.co for v in m.vertices]
        lo=[min(c[i] for c in coords) for i in range(3)];hi=[max(c[i] for c in coords) for i in range(3)]
        assert all(abs(a-b)<.00025 for a,b in zip(lo,expectedLo)),(kind,name,lo,expectedLo)
        assert all(abs(a-b)<.00025 for a,b in zip(hi,expectedHi)),(kind,name,hi,expectedHi)
        assert len(m.materials)==1
        assert min(t.area for t in m.loop_triangles)>1e-10
        assert all(0<=a<=1 for v in m.uv_layers.active.data for a in v.uv)
        edges=collections.Counter(tuple(sorted((f.vertices[i],f.vertices[(i+1)%len(f.vertices)]))) for f in m.polygons for i in range(len(f.vertices)))
        assert all(n==2 for n in edges.values()),(kind,name,collections.Counter(edges.values()))
        # No frame geometry may bridge the opening below head height. On cut
        # variants both jambs stop at exact legacy 0.484; no higher obstruction.
        if name.startswith('Frame'):
            assert all(abs(c.x)>=.750 or c.z>=2.50 for c in coords),(kind,name)
        allstats[kind+'/'+name]={'vertices':len(m.vertices),'triangles':len(m.loop_triangles),'bounds':[lo,hi],'material':o.active_material.name,'manifold':True}
        print(kind,name,len(m.vertices),len(m.loop_triangles),'PASS',flush=True)
(p.parent.parent/'Source'/'import_audit.json').write_text(json.dumps(allstats,indent=2))
print('ALL 16 PASS')
