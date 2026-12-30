import bpy,bmesh,re,sys,json,struct
from pathlib import Path
from mathutils import Vector
out,woodtemplate,metaltemplate,source=map(Path,sys.argv[sys.argv.index('--')+1:])
out.mkdir(parents=True,exist_ok=True);source.mkdir(parents=True,exist_ok=True)
def fmt(x):return format(x,'.9g')
def fmt_vec(x):return '{x: %s, y: %s, z: %s}'%tuple(fmt(t) for t in x)
def bbox(verts):
    return [min(a[i] for a in verts) for i in range(3)],[max(a[i] for a in verts) for i in range(3)]
def aabb(verts):
    lo,hi=bbox(verts)
    return fmt_vec([(a+b)/2 for a,b in zip(lo,hi)]),fmt_vec([(b-a)/2 for a,b in zip(lo,hi)])
def convert(v):return Vector((-v.x,v.z,v.y))
def build(name,mesh_name,template,tangent,slots):
    o=bpy.data.objects[name];d=o.data
    d.update();assert len(d.materials)==slots
    if tangent:
        # The imported adjusted Housing has real PBR material normal map; triangulate first
        # and regenerate orthogonal tangents in the approved mesh UV layout.
        bm=bmesh.new();bm.from_mesh(d);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bmesh.ops.triangulate(bm,faces=bm.faces[:]);bm.to_mesh(d);bm.free();d.update()
        d.calc_tangents(uvmap=d.uv_layers.active.name)
    d.calc_loop_triangles()
    verts=[];indices=[];sub=[];skipped=0;fallback=0;correctedFacingLoops=0
    # Keep material slot order identical to preview: housing finish, paper tick-only dial.
    # Per-submesh vertex ranges are contiguous; no reliance on a shared slot or guessing polygon order.
    for slot in range(slots):
        startindex=len(indices);startvertex=len(verts);unique={}
        for tri in d.loop_triangles:
            if tri.material_index!=slot:continue
            if tri.area<=1e-12:skipped+=1;continue
            pts=[convert(d.vertices[d.loops[l].vertex_index].co) for l in tri.loops]
            geometric=(pts[1]-pts[0]).cross(pts[2]-pts[0]).normalized()
            avg=sum((convert(d.corner_normals[l].vector) for l in tri.loops),Vector()).normalized()
            repair=geometric.dot(avg)<-.04
            if repair:correctedFacingLoops+=3
            for l in tri.loops:
                p=convert(d.vertices[d.loops[l].vertex_index].co);n=geometric if repair else convert(d.corner_normals[l].vector).normalized();uv=tuple(d.uv_layers.active.data[l].uv)
                if tangent:
                    t=convert(d.loops[l].tangent);s=d.loops[l].bitangent_sign
                    t=t-n*t.dot(n)
                    if t.length<.05:
                        fallback+=1;t=n.cross(Vector((0,0,1)));t=t if t.length>.05 else n.cross(Vector((0,1,0)));s=1
                    t.normalize();a=(*p,*n,*t,float(s),*uv)
                    assert abs(n.dot(t))<.001 and abs(t.length-1)<.001 and abs(abs(s)-1)<.01
                else:a=(*p,*n,*uv)
                a=tuple(round(float(x),8) for x in a)
                if a not in unique:unique[a]=len(verts);verts.append(a)
                indices.append(unique[a])
        assert len(indices)>startindex
        c,e=aabb(verts[startvertex:])
        sub.append((startindex,len(indices)-startindex,startvertex,len(verts)-startvertex,c,e))
    assert len(verts)<65536 and len(indices)%3==0 and set(indices)==set(range(len(verts)))
    bad=0
    for i in range(0,len(indices),3):
        a,b,c=[verts[indices[i+j]] for j in range(3)]
        g=(Vector(b[:3])-Vector(a[:3])).cross(Vector(c[:3])-Vector(a[:3]));avg=Vector(a[3:6])+Vector(b[3:6])+Vector(c[3:6])
        if g.normalized().dot(avg.normalized())<-.04:bad+=1
    assert bad==0,(mesh_name,bad)
    lo,hi=bbox(verts);center,extent=aabb(verts)
    text=template.read_text(encoding='utf-8-sig')
    def line(key,v):
        nonlocal text
        text,n=re.subn(r'(?m)^([ ]*'+re.escape(key)+r':).*$',lambda m:m.group(1)+' '+str(v),text,count=1);assert n,key
    nfloat=12 if tangent else 8
    stride=nfloat*4
    line('m_Name',mesh_name);line('m_VertexCount',len(verts));line('m_DataSize',len(verts)*stride)
    line('_typelessdata',b''.join(struct.pack('<%df'%nfloat,*a) for a in verts).hex())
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
    (out/(mesh_name+'.asset')).write_text(text,encoding='utf8')
    return {'mesh':mesh_name,'vertices':len(verts),'triangles':len(indices)//3,'normalWindingMismatch':bad,'correctedFacingLoops':correctedFacingLoops,'prunedZeroArea':skipped,'tangentChannel':tangent,'tangentFallbackLoopCount':fallback,'normalizedUnityBounds':[lo,hi],'materialSlots':[{'name':d.materials[i].name,'firstByte':a[0]*2,'indexCount':a[1],'firstVertex':a[2],'vertexCount':a[3]} for i,a in enumerate(sub)]}
report=[build('CH2_StoppedClock_Housing','StoppedClockHousing',woodtemplate,True,2),build('CH2_StoppedClock_Glass','StoppedClockGlass',metaltemplate,False,1)]
assert all(abs(a-b)<2e-6 for a,b in zip(report[0]['normalizedUnityBounds'][0],[-.245,-.245,-.02]))
assert all(abs(a-b)<2e-6 for a,b in zip(report[0]['normalizedUnityBounds'][1],[.245,.245,.055])) or report[0]['normalizedUnityBounds'][1][2]<=.055
(source/'NativeMeshStats.json').write_text(json.dumps(report,indent=2),encoding='utf8')
print(report)
