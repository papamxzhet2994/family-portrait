import bpy,math,sys,re,json,struct
from pathlib import Path
from mathutils import Vector,Quaternion
out,template,source=map(Path,sys.argv[sys.argv.index('--')+1:])
out.mkdir(parents=True,exist_ok=True);source.mkdir(parents=True,exist_ok=True)
original=template.read_text(encoding='utf-8-sig')
def fmt(x):return format(x,'.9g')
def fmt_vec(x):return '{x: %s, y: %s, z: %s}'%tuple(fmt(t) for t in x)
def bbox(verts):
    lo=[min(a[i] for a in verts) for i in range(3)];hi=[max(a[i] for a in verts) for i in range(3)]
    return lo,hi
def build(o,name,scale,convert):
    d=o.data;d.update();d.calc_loop_triangles()
    assert len(d.materials)==1
    verts=[];indices=[];unique={};skipped=0
    for tri in d.loop_triangles:
        if tri.area<=1e-10:skipped+=1;continue
        for l in tri.loops:
            v=convert(d.vertices[d.loops[l].vertex_index].co);n=convert(d.corner_normals[l].vector)
            p=tuple(v[i]/scale[i] for i in range(3));n=Vector(tuple(n[i]*scale[i] for i in range(3))).normalized()
            a=tuple(round(float(x),8) for x in (*p,*n,*d.uv_layers.active.data[l].uv))
            if a not in unique:unique[a]=len(verts);verts.append(a)
            indices.append(unique[a])
    assert len(verts)<65536 and len(indices)%3==0 and set(indices)==set(range(len(verts)))
    bad=0
    for i in range(0,len(indices),3):
        a,b,c=[verts[indices[i+j]] for j in range(3)]
        g=(Vector(b[:3])-Vector(a[:3])).cross(Vector(c[:3])-Vector(a[:3]));avg=Vector(a[3:6])+Vector(b[3:6])+Vector(c[3:6])
        if g.normalized().dot(avg.normalized())<-.04:bad+=1
    assert bad/(len(indices)/3)<.03,(name,bad)
    lo,hi=bbox(verts);assert all(abs(a+.5)<.00001 for a in lo) and all(abs(a-.5)<.00001 for a in hi),(name,lo,hi)
    center=fmt_vec([(a+b)/2 for a,b in zip(lo,hi)]);extent=fmt_vec([(b-a)/2 for a,b in zip(lo,hi)])
    text=original
    def line(key,v):
        nonlocal text
        text,n=re.subn(r'(?m)^([ ]*'+re.escape(key)+r':).*$',lambda m:m.group(1)+' '+str(v),text,count=1);assert n,key
    line('m_Name',name);line('indexCount',len(indices));line('vertexCount',len(verts));line('m_VertexCount',len(verts));line('m_DataSize',len(verts)*32)
    line('_typelessdata',b''.join(struct.pack('<8f',*a) for a in verts).hex())
    line('m_IndexBuffer',struct.pack('<%dH'%len(indices),*indices).hex())
    text=re.sub(r'(?m)^([ ]*m_Center:).*$',r'\1 '+center,text)
    text=re.sub(r'(?m)^([ ]*m_Extent:).*$',r'\1 '+extent,text)
    (out/(name+'.asset')).write_text(text,encoding='utf8')
    # Preserve editable physical source geometry as separate source FBX. These aren't used
    # directly by the prefab, whose exact nonuniform legacy scales are retained with native mesh.
    old=o.location.copy()
    o.location=(0,0,-min(v.co.z for v in d.vertices))
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    bpy.ops.export_scene.fbx(filepath=str(source/(name+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,path_mode='COPY',embed_textures=True)
    o.location=old
    return {'mesh':name,'vertices':len(verts),'triangles':len(indices)//3,'normalWindingMismatch':bad,'prunedZeroArea':skipped,'normalizedBounds':[lo,hi],'materialSlots':1},verts
# Detached leaf's original thin dimension is LOCAL X, not local Z. Door face normal
# Blender +Y -> Unity +X; width +X -> LOCAL Z, +Z height -> LOCAL Y (det +1).
D=(.06,1.92,.91);P=(.47,1.42,.16)
sD,vD=build(bpy.data.objects['CH2_PulledOffWardrobeDoor'],'PulledOffWardrobeDoor',D,lambda v:(v.y,v.z,v.x))
# The split panel has the ordinary authored width, height, thickness X/Y/Z.
sP,vP=build(bpy.data.objects['CH2_SplitWardrobePanel'],'SplitWardrobePanel',P,lambda v:(v.x,v.z,-v.y))
doorPos=[[-3.4,1.37,3.03],[3.45,1.45,2.61],[3.9,.88,-4.58]]
doorQ=[[.11248211,-.3014274,.19423433,.9266943],[.22000581,.49432117,.04445944,.83980197],[.20271498,.27647123,.09636303,.9344434]]
panelPos=[[-6.9,.72,-4.38],[-6.39,.72,-4.20],[-5.88,.72,-4.02],[-5.37,.72,-3.84]]
panelQ=[[0,.1305262,0,.9914449],[0,.22495104,0,.97437006],[0,.31730464,0,.94832367],[0,.40673664,0,.9135454]]
def placements(verts,scale,pos,quat,front):
    # All actual rendered vertices stay inside the old authored oriented cube
    # (therefore no additional obstruction or changed spatial lane can be introduced).
    q=Quaternion((quat[3],quat[0],quat[1],quat[2]));q.normalize()
    world=[Vector(pos)+q@Vector(tuple(v[i]*scale[i] for i in range(3))) for v in verts]
    cube=[Vector(pos)+q@Vector((x*scale[0]*.5,y*scale[1]*.5,z*scale[2]*.5)) for x in [-1,1] for y in [-1,1] for z in [-1,1]]
    a,b=bbox(world);c,d=bbox(cube)
    assert all(a[i]>=c[i]-.00001 and b[i]<=d[i]+.00001 for i in range(3))
    return {'position':pos,'rotation':quat,'oldWorldBounds':[c,d],'newWorldBounds':[a,b],'frontWorld':list(q@Vector(front))}
report={'meshes':[sD,sP],'doorAxisMapping':'Blender XYZ -> Unity YZX (thin local X)','panelAxisMapping':'Blender XYZ -> Unity XZ(-Y)','doorPlacements':[placements(vD,D,p,q,[1,0,0]) for p,q in zip(doorPos,doorQ)],'panelPlacements':[placements(vP,P,p,q,[0,0,-1]) for p,q in zip(panelPos,panelQ)]}
(source/'NativeMeshStats.json').write_text(json.dumps(report,indent=2),encoding='utf8')
print(sD,sP,'7 OBB placement checks passed')
