import bpy,bmesh,re,sys,json,struct
from pathlib import Path
from mathutils import Vector
out,template,source=map(Path,sys.argv[sys.argv.index('--')+1:])
out.mkdir(parents=True,exist_ok=True);source.mkdir(parents=True,exist_ok=True)
def fmt(x):return format(x,'.9g')
def fv(x):return '{x: %s, y: %s, z: %s}'%tuple(fmt(t) for t in x)
def aabb(verts):
    lo=[min(a[i] for a in verts) for i in range(3)];hi=[max(a[i] for a in verts) for i in range(3)]
    return lo,hi,fv([(a+b)/2 for a,b in zip(lo,hi)]),fv([(b-a)/2 for a,b in zip(lo,hi)])
def build(name,kind,slots):
    o=bpy.data.objects[name];d=o.data;assert len(d.materials)==slots
    # Existing room GameObjects keep original scales. Mesh normalized inversely to
    # their exact physical width/height/depth with tiny authored floor-seat correction.
    S=(.46,2.50,.12) if kind=='slat' else (.29,.25,.31)
    def convert(v,normal=False):
        if normal:return Vector((v.x*S[0],v.z*S[1],-v.y*S[2]))
        return Vector((v.x/S[0],v.z/S[1],-v.y/S[2]))
    d.update();d.calc_loop_triangles()
    verts=[];indices=[];sub=[];skipped=0;corrected=0
    for slot in range(slots):
        startindex=len(indices);startvertex=len(verts);unique={}
        for tri in d.loop_triangles:
            if tri.material_index!=slot:continue
            if tri.area<=1e-12:skipped+=1;continue
            pts=[convert(d.vertices[d.loops[l].vertex_index].co) for l in tri.loops]
            geometric=(pts[1]-pts[0]).cross(pts[2]-pts[0])
            if geometric.length<1e-12:skipped+=1;continue
            geometric.normalize()
            avg=sum((convert(d.corner_normals[l].vector,True).normalized() for l in tri.loops),Vector()).normalized()
            repair=geometric.dot(avg)<-.04
            if repair:corrected+=3
            for l in tri.loops:
                p=convert(d.vertices[d.loops[l].vertex_index].co);r=convert(d.corner_normals[l].vector,True);n=geometric if repair or r.length<1e-8 else r.normalized();uv=tuple(d.uv_layers.active.data[l].uv)
                a=tuple(round(float(x),8) for x in (*p,*n,*uv))
                if a not in unique:unique[a]=len(verts);verts.append(a)
                indices.append(unique[a])
        assert len(indices)>startindex
        lo,hi,c,e=aabb(verts[startvertex:])
        sub.append((startindex,len(indices)-startindex,startvertex,len(verts)-startvertex,c,e))
    assert len(verts)<65536 and len(indices)%3==0 and set(indices)==set(range(len(verts)))
    bad=0
    for i in range(0,len(indices),3):
        a,b,c=[verts[indices[i+j]] for j in range(3)]
        g=(Vector(b[:3])-Vector(a[:3])).cross(Vector(c[:3])-Vector(a[:3]));avg=Vector(a[3:6])+Vector(b[3:6])+Vector(c[3:6])
        if g.normalized().dot(avg.normalized())<-.04:bad+=1
    assert bad==0,(name,bad)
    lo,hi,center,extent=aabb(verts)
    text=template.read_text(encoding='utf-8-sig')
    def line(key,v):
        nonlocal text
        text,n=re.subn(r'(?m)^([ ]*'+re.escape(key)+r':).*$',lambda m:m.group(1)+' '+str(v),text,count=1);assert n,key
    line('m_Name',name);line('m_VertexCount',len(verts));line('m_DataSize',len(verts)*32)
    line('_typelessdata',b''.join(struct.pack('<8f',*a) for a in verts).hex())
    line('m_IndexBuffer',struct.pack('<%dH'%len(indices),*indices).hex())
    sm='  m_SubMeshes:\n'
    for start,count,first,vc,c,e in sub:
        sm+=f'''  - serializedVersion: 2
    firstByte: {start*2}
    indexCount: {count}
    topology: 0
    baseVertex: 0
    firstVertex: {first}
    vertexCount: {vc}
    localAABB:
      m_Center: {c}
      m_Extent: {e}
'''
    text,n=re.subn(r'(?ms)^  m_SubMeshes:\n.*?(?=^  m_Shapes:)',lambda m:sm,text,count=1);assert n==1
    text,n=re.subn(r'(?ms)^  m_LocalAABB:\n    m_Center:.*?\n    m_Extent:.*?\n',f'  m_LocalAABB:\n    m_Center: {center}\n    m_Extent: {extent}\n',text,count=1);assert n==1
    lod='    m_SubMeshes:\n'+('    - serializedVersion: 2\n      m_Levels:\n      - serializedVersion: 1\n        m_IndexStart: 0\n        m_IndexCount: 0\n'*slots)
    text,n=re.subn(r'(?ms)^    m_SubMeshes:\n.*$',lambda m:lod,text,count=1);assert n==1
    (out/(name+'.asset')).write_text(text,encoding='utf8')
    return {'mesh':name,'vertices':len(verts),'triangles':len(indices)//3,'normalWindingMismatch':bad,'correctedFacingLoops':corrected,'prunedZeroArea':skipped,'normalizedUnityBounds':[lo,hi],'materialSlots':[{'name':d.materials[i].name,'firstByte':a[0]*2,'indexCount':a[1],'firstVertex':a[2],'vertexCount':a[3]} for i,a in enumerate(sub)]}
report=[build('LegacyStageSlat_'+str(i),'slat',1) for i in [1,2,3]]+[build('LegacyStageToyBlock_'+c,'toy',1) for c in ['Blue','Ochre','Red','Green']]
(source/'NativeMeshStats.json').write_text(json.dumps(report,indent=2),encoding='utf8')
print(report)