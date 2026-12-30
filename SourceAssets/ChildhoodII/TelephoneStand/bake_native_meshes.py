import bpy,math,sys,re,json,struct
from pathlib import Path
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
out,template,source,repo=map(Path,sys.argv[sys.argv.index('--')+1:])
out.mkdir(parents=True,exist_ok=True);source.mkdir(parents=True,exist_ok=True)
original=template.read_text(encoding='utf-8-sig')
stand=bpy.data.objects['CH2_UnsteadyTelephoneStand']
phone_path=repo/'Assets/_Game/Resources/ChildhoodIFurniture/RotaryTelephone/Model.fbx'
before=set(bpy.data.objects);bpy.ops.import_scene.fbx(filepath=str(phone_path))
phones=[o for o in bpy.data.objects if o not in before and o.type=='MESH'];assert len(phones)==1
phone=phones[0];mw=phone.matrix_world.copy();phone.parent=None;phone.matrix_world=mw
bpy.ops.object.select_all(action='DESELECT');phone.select_set(True);bpy.context.view_layer.objects.active=phone
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
bpy.context.view_layer.update()
def fmt(x):return format(x,'.9g')
def fmt_vec(x):return '{x: %s, y: %s, z: %s}'%tuple(fmt(t) for t in x)
def bbox(verts):
    lo=[min(a[i] for a in verts) for i in range(3)];hi=[max(a[i] for a in verts) for i in range(3)]
    return lo,hi
def build(o,name,scale,center):
    d=o.data;d.update();d.calc_loop_triangles();assert len(d.materials)==1
    verts=[];indices=[];unique={};skipped=0
    for tri in d.loop_triangles:
        if tri.area<=1e-10:skipped+=1;continue
        for l in tri.loops:
            v=d.vertices[d.loops[l].vertex_index].co;n=d.corner_normals[l].vector
            # Blender +Y front -> Unity -Z; preserving physical vertical +Z -> +Y.
            p=(v.x/scale[0],(v.z-center)/scale[1],-v.y/scale[2])
            n=Vector((n.x*scale[0],n.z*scale[1],-n.y*scale[2])).normalized()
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
    lo,hi=bbox(verts);centerVec=fmt_vec([(a+b)/2 for a,b in zip(lo,hi)]);extent=fmt_vec([(b-a)/2 for a,b in zip(lo,hi)])
    text=original
    def line(key,v):
        nonlocal text
        text,n=re.subn(r'(?m)^([ ]*'+re.escape(key)+r':).*$',lambda m:m.group(1)+' '+str(v),text,count=1);assert n,key
    line('m_Name',name);line('indexCount',len(indices));line('vertexCount',len(verts));line('m_VertexCount',len(verts));line('m_DataSize',len(verts)*32)
    line('_typelessdata',b''.join(struct.pack('<8f',*a) for a in verts).hex())
    line('m_IndexBuffer',struct.pack('<%dH'%len(indices),*indices).hex())
    text=re.sub(r'(?m)^([ ]*m_Center:).*$',r'\1 '+centerVec,text)
    text=re.sub(r'(?m)^([ ]*m_Extent:).*$',r'\1 '+extent,text)
    (out/(name+'.asset')).write_text(text,encoding='utf8')
    return {'mesh':name,'vertices':len(verts),'triangles':len(indices)//3,'normalWindingMismatch':bad,'prunedZeroArea':skipped,'localBounds':[lo,hi]}
stats=[build(stand,'UnsteadyTelephoneStand',(.92,.56,.66),.28),build(phone,'ApprovedRotaryTelephone',(1.,1.,1.),0.)]
lo,hi=bbox([v.co for v in stand.data.vertices]);assert all(abs(a-b)<.00001 for a,b in zip(lo,[-.46,-.33,0])) and all(abs(a-b)<.00001 for a,b in zip(hi,[.46,.33,.569]))
plo,phi=bbox([v.co for v in phone.data.vertices]);assert abs(plo[2]+.001)<.00002
# Verify support with the *serialized* existing yaw difference (phone 135°, stand 9°).
# The physical old location y=.57 is unchanged; the approved handset should rest on the top.
bvh=BVHTree.FromPolygons([v.co for v in stand.data.vertices],[tuple(p.vertices) for p in stand.data.polygons])
rot=Matrix.Rotation(math.radians(135-9),3,'Z')
bottom=[rot@v.co for v in phone.data.vertices if abs(v.co.z-plo[2])<.000015]
assert len(bottom)>=3
contacts=[]
for v in bottom:
    hit,n,idx,dist=bvh.ray_cast(Vector((v.x,v.y,.93)),Vector((0,0,-1)),1.0)
    assert hit is not None
    gap=.57+v.z-hit.z;contacts.append(gap);assert abs(gap)<.0005,(v,hit,gap)
feet=[]
for sx in [-1,1]:
    for sy in [-1,1]:
        low=min(v.co.z for v in stand.data.vertices if sx*v.co.x>.2 and sy*v.co.y>.13)
        feet.append(low);assert abs(low)<.00001
report={'meshes':stats,'standBoundsMetersBlender':[lo,hi],'approvedPhoneBoundsMetersBlender':[plo,phi],
'phoneYawMinusStandDegrees':126,'phoneSupportSamples':len(contacts),'minGapMeters':min(contacts),'maxGapMeters':max(contacts),'fourFeetY':feet,'authoredPosPhone':[3.7,.57,2.65],'authoredPosStand':[3.7,.28,2.65]}
(source/'NativeMeshStats.json').write_text(json.dumps(report,indent=2),encoding='utf8')
print(report)
