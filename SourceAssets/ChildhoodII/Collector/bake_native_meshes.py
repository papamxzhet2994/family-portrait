import bpy,bmesh,re,sys,json,struct
from pathlib import Path
from mathutils import Vector
out,mountout,tangenttemplate,plainTemplate,source=map(Path,sys.argv[sys.argv.index('--')+1:])
out.mkdir(parents=True,exist_ok=True);source.mkdir(parents=True,exist_ok=True)
def fmt(x):return format(x,'.9g')
def fv(x):return '{x: %s, y: %s, z: %s}'%tuple(fmt(t) for t in x)
def bbox(verts):
    lo=[min(a[i] for a in verts) for i in range(3)];hi=[max(a[i] for a in verts) for i in range(3)];return lo,hi
def convert(v):return Vector((v.x,v.z,-v.y))
def build(name,mesh_name,template,tangent):
    o=bpy.data.objects[name];d=o.data;d.update();assert len(d.materials)==1
    if tangent:
        bm=bmesh.new();bm.from_mesh(d);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bmesh.ops.triangulate(bm,faces=bm.faces[:]);bm.to_mesh(d);bm.free();d.update()
        d.calc_tangents(uvmap=d.uv_layers.active.name)
    d.calc_loop_triangles()
    verts=[];indices=[];unique={};skipped=0;fallback=0;corrected=0
    for tri in d.loop_triangles:
        if tri.area<=1e-12:skipped+=1;continue
        pts=[convert(d.vertices[d.loops[l].vertex_index].co) for l in tri.loops]
        geometric=(pts[1]-pts[0]).cross(pts[2]-pts[0])
        if geometric.length<1e-12:skipped+=1;continue
        geometric.normalize()
        avg=sum((convert(d.corner_normals[l].vector) for l in tri.loops),Vector()).normalized()
        repair=geometric.dot(avg)<-.04
        if repair:corrected+=3
        for l in tri.loops:
            p=convert(d.vertices[d.loops[l].vertex_index].co);raw=convert(d.corner_normals[l].vector);uv=tuple(d.uv_layers.active.data[l].uv)
            invalid=raw.length<.5
            if invalid and not repair:corrected+=1
            n=geometric if repair or invalid else raw.normalized()
            assert abs(n.length-1)<.001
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
    assert len(verts)<65536 and len(indices)%3==0 and set(indices)==set(range(len(verts)))
    bad=0
    for i in range(0,len(indices),3):
        a,b,c=[verts[indices[i+j]] for j in range(3)]
        g=(Vector(b[:3])-Vector(a[:3])).cross(Vector(c[:3])-Vector(a[:3]));avg=Vector(a[3:6])+Vector(b[3:6])+Vector(c[3:6])
        if g.normalized().dot(avg.normalized())<-.04:bad+=1
    assert bad==0,(mesh_name,bad)
    lo,hi=bbox(verts);center=fv([(a+b)/2 for a,b in zip(lo,hi)]);extent=fv([(b-a)/2 for a,b in zip(lo,hi)])
    text=template.read_text(encoding='utf-8-sig')
    def line(key,v):
        nonlocal text
        text,n=re.subn(r'(?m)^([ ]*'+re.escape(key)+r':).*$',lambda m:m.group(1)+' '+str(v),text,count=1);assert n,key
    nfloat=12 if tangent else 8
    stride=nfloat*4
    line('m_Name',mesh_name);line('indexCount',len(indices));line('vertexCount',len(verts));line('m_VertexCount',len(verts));line('m_DataSize',len(verts)*stride)
    line('_typelessdata',b''.join(struct.pack('<%df'%nfloat,*a) for a in verts).hex())
    line('m_IndexBuffer',struct.pack('<%dH'%len(indices),*indices).hex())
    text=re.sub(r'(?m)^([ ]*m_Center:).*$',r'\1 '+center,text);text=re.sub(r'(?m)^([ ]*m_Extent:).*$',r'\1 '+extent,text)
    (out/(mesh_name+'.asset')).write_text(text,encoding='utf8')
    return {'mesh':mesh_name,'vertices':len(verts),'triangles':len(indices)//3,'normalWindingMismatch':bad,'correctedFacingLoops':corrected,'prunedZeroArea':skipped,'tangentChannel':tangent,'tangentFallbackLoopCount':fallback,'normalizedUnityBounds':[lo,hi],'materialSlots':1}

# Ring pieces are already in local MountCases physical coordinates. The object.x offset
# was only for the studio preview; never bake it into gameplay coordinates.
rings=[bpy.data.objects['CH2_MountCase_loose_ring_'+str(i)] for i in [1,2,3]]
bpy.ops.object.select_all(action='DESELECT')
for o in rings:
    o.location=(0,0,0)
    o.select_set(True)
bpy.context.view_layer.objects.active=rings[0];bpy.ops.object.join();o=bpy.context.object;o.name='CH2_MountCase_loose_rings';bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
assert len(o.data.materials)==1
report=[
 build('CH2_CollectorShelf_FPR_CornerDisplayCabinet_Wood','RoutedCollectorCabinet',plainTemplate,False),
 build('CH2_CollectorShelf_FPR_DrawerChest','CardFrames',plainTemplate,False),
 build('CH2_CollectorShelf_Schoolpaperandchalk','BlankInventorySlips',tangenttemplate,True)]
out=mountout
report.append(build('CH2_MountCase_loose_rings','TurnedLooseRings',plainTemplate,False))
(source/'NativeMeshStats.json').write_text(json.dumps(report,indent=2),encoding='utf8')
print(report)