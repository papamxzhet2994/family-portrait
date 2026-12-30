import bpy,bmesh,math,struct,sys,re,json,os
from pathlib import Path
from mathutils import Vector
args=sys.argv[sys.argv.index('--')+1:]
out=Path(args[0]); template=Path(args[1]); source=Path(args[2])
out.mkdir(parents=True,exist_ok=True)
original=template.read_text(encoding='utf-8-sig')
obj=bpy.data.objects['CH2_CollapsedPuppetBooth']
# Align all winding/normal pairs for opaque single sided molded wood and cloth.
bm=bmesh.new();bm.from_mesh(obj.data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(obj.data);bm.free()
m=obj.data;m.update();m.calc_loop_triangles()
bpy.context.view_layer.objects.active=obj
bpy.ops.object.select_all(action='DESELECT');obj.select_set(True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(source/'CollapsedPuppetBooth.blend'))
bpy.ops.export_scene.fbx(filepath=str(source/'CollapsedPuppetBooth.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,path_mode='COPY',embed_textures=True)
assert len(m.materials)==2
indices={0:[],1:[]};vertices={0:[],1:[]};unique={0:{},1:{}}
def uvec(v):return (float(v.x),float(v.z),-float(v.y))
def rec(l):
    co=uvec(m.vertices[m.loops[l].vertex_index].co)
    n=uvec(m.corner_normals[l].vector)
    uv=m.uv_layers.active.data[l].uv
    return tuple(round(float(x),8) for x in (*co,*n,*uv))
ndeg=0
for tri in m.loop_triangles:
    if tri.area <=1e-10:ndeg+=1;continue
    k=m.polygons[tri.polygon_index].material_index
    for l in tri.loops:
        v=rec(l)
        if v not in unique[k]:
            unique[k][v]=len(vertices[k]);vertices[k].append(v)
        indices[k].append(unique[k][v])
def fstr(x):return format(x,'.9g')
def fmt_vec(v):return '{x: %s, y: %s, z: %s}'%tuple(fstr(x) for x in v)
def write_native(k,name):
    v=vertices[k];ii=indices[k]
    assert len(v)<65536 and len(ii)%3==0 and set(ii)==set(range(len(v)))
    assert all(math.isfinite(x) for a in v for x in a)
    lo=[min(a[i] for a in v) for i in range(3)];hi=[max(a[i] for a in v) for i in range(3)]
    center=fmt_vec([(a+b)/2 for a,b in zip(lo,hi)]);extent=fmt_vec([(b-a)/2 for a,b in zip(lo,hi)])
    text=original
    def line(key,value):
        nonlocal text
        text,n=re.subn(r'(?m)^([ ]*'+re.escape(key)+r':).*$',lambda m:m.group(1)+' '+value,text,count=1)
        assert n==1,key
    line('m_Name',name)
    line('indexCount',str(len(ii)));line('vertexCount',str(len(v)));line('m_VertexCount',str(len(v)));line('m_IndexBuffer',struct.pack('<%dH'%len(ii),*ii).hex())
    line('m_DataSize',str(len(v)*32));line('_typelessdata',b''.join(struct.pack('<8f',*a) for a in v).hex())
    text=re.sub(r'(?m)^([ ]*m_Center:).*$',r'\1 '+center,text)
    text=re.sub(r'(?m)^([ ]*m_Extent:).*$',r'\1 '+extent,text)
    # Verify vertex streams, clockwise convention as existing native Tableaux mesh (cross dot geometric normal positive).
    nlow=0;badnorm=0
    for n in range(0,len(ii),3):
        a,b,c=[v[ii[n+j]] for j in range(3)]
        g=(Vector(b[:3])-Vector(a[:3])).cross(Vector(c[:3])-Vector(a[:3]))
        avg=Vector(a[3:6])+Vector(b[3:6])+Vector(c[3:6])
        if g.normalized().dot(avg.normalized())<-.04:badnorm+=1
        if g.length<1e-10:nlow+=1
    assert badnorm/float(len(ii)/3)<.03,(name,badnorm)
    (out/(name+'.asset')).write_text(text,encoding='utf8')
    return {'material':m.materials[k].name,'mesh':name,'vertices':len(v),'triangles':len(ii)//3,'bounds':[lo,hi],'negativeNormalWinding':badnorm,'degenerateAfterQuantization':nlow}
all_results=[]
for k,material in enumerate(m.materials):
    name='Backdrop' if material.name=='Worn printed linen' else 'WoodAndCurtains'
    all_results.append(write_native(k,name))
assert {r['mesh'] for r in all_results}=={'WoodAndCurtains','Backdrop'}
(out/'NativeMeshStats.json').write_text(json.dumps({'meshes':all_results,'prunedZeroArea':ndeg},indent=2),encoding='utf8')
print(all_results)
