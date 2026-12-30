import bpy,sys,math,struct,re,json
from mathutils import Vector
from pathlib import Path
out,template,source=map(Path,sys.argv[sys.argv.index('--')+1:])
out.mkdir(parents=True,exist_ok=True);source.mkdir(parents=True,exist_ok=True)
original=template.read_text(encoding='utf-8-sig')
scale=Vector((1.04,.52,.67))
def fmt(x):return format(x,'.9g')
def fmt_vec(x):return '{x: %s, y: %s, z: %s}'%tuple(fmt(t) for t in x)
def bbox(verts):
    lo=[min(a[i] for a in verts) for i in range(3)];hi=[max(a[i] for a in verts) for i in range(3)]
    return lo,hi
def position(v):
    return (v.x/1.04,(v.z-.26)/.52,-v.y/.67)
def normal(v):
    return Vector((v.x*1.04,v.z*.52,-v.y*.67)).normalized()
def build(k):
    obj=bpy.data.objects['CH2_CollapsedBench_'+k];m=obj.data;m.update();m.calc_loop_triangles()
    verts=[];indices=[];unique={};skipped=0
    assert len(m.materials)==1
    for tri in m.loop_triangles:
        if tri.area<=1e-10:skipped+=1;continue
        for l in tri.loops:
            p=position(m.vertices[m.loops[l].vertex_index].co)
            v=tuple(round(float(a),8) for a in (*p,*normal(m.corner_normals[l].vector),*m.uv_layers.active.data[l].uv))
            if v not in unique:unique[v]=len(verts);verts.append(v)
            indices.append(unique[v])
    assert len(verts)<65536 and len(indices)%3==0 and set(indices)==set(range(len(verts)))
    bad=0
    for i in range(0,len(indices),3):
        a,b,c=[verts[indices[i+j]] for j in range(3)]
        g=(Vector(b[:3])-Vector(a[:3])).cross(Vector(c[:3])-Vector(a[:3]));avg=Vector(a[3:6])+Vector(b[3:6])+Vector(c[3:6])
        if g.normalized().dot(avg.normalized())<-.04:bad+=1
    assert bad/(len(indices)/3)<.03,(k,bad)
    lo,hi=bbox(verts);wlo=(lo[0]*1.04,lo[1]*.52+.29,lo[2]*.67);whi=(hi[0]*1.04,hi[1]*.52+.29,hi[2]*.67)
    assert abs(wlo[0]+.52)<.00001 and abs(whi[0]-.52)<.00001 and abs(wlo[2]+.335)<.00001 and abs(whi[2]-.335)<.00001
    assert abs(wlo[1])<.00001 and abs(whi[1]-.55)<.00001
    feet=[]
    for sx in [-1,1]:
        for sz in [-1,1]:
            q=min(v[1]*.52+.29 for v in verts if sx*v[0]>.19 and sz*v[2]>.15)
            assert abs(q)<.001,(k,sx,sz,q)
            feet.append({'quadrant':[sx,sz],'lowestWorldY':q})
    center=fmt_vec([(a+b)/2 for a,b in zip(lo,hi)]);extent=fmt_vec([(b-a)/2 for a,b in zip(lo,hi)])
    text=original
    def line(key,v):
        nonlocal text
        text,n=re.subn(r'(?m)^([ ]*'+re.escape(key)+r':).*$',lambda m:m.group(1)+' '+str(v),text,count=1);assert n,key
    n='CollapsedBench'+k
    line('m_Name',n);line('indexCount',len(indices));line('vertexCount',len(verts));line('m_VertexCount',len(verts));line('m_DataSize',len(verts)*32)
    line('_typelessdata',b''.join(struct.pack('<8f',*a) for a in verts).hex())
    line('m_IndexBuffer',struct.pack('<%dH'%len(indices),*indices).hex())
    text=re.sub(r'(?m)^([ ]*m_Center:).*$',r'\1 '+center,text)
    text=re.sub(r'(?m)^([ ]*m_Extent:).*$',r'\1 '+extent,text)
    (out/(n+'.asset')).write_text(text,encoding='utf8')
    # Standalone source FBX at physical ground contact, not a Unity replacement mesh
    # (the latter is normalized to the exact legacy authored nonuniform scale).
    loc=obj.location.copy();obj.location=(0,0,.03)
    bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);bpy.context.view_layer.objects.active=obj
    bpy.ops.export_scene.fbx(filepath=str(source/(n+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,path_mode='COPY',embed_textures=True)
    obj.location=loc
    return {'mesh':n,'vertices':len(verts),'triangles':len(indices)//3,'normalWindingMismatch':bad,'prunedZeroArea':skipped,'localBounds':[lo,hi],'worldBoundsRelativeToRoomLocationXZ':[wlo,whi],'floorContacts':feet}
report=[build(k) for k in ['A','B']]
(source/'NativeMeshStats.json').write_text(json.dumps(report,indent=2),encoding='utf8')
print(report)
