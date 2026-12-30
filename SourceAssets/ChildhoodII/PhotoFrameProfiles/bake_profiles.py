import os,sys,math,bpy,bmesh
from math import sin,cos,pi
from mathutils import Vector
from pathlib import Path
args=sys.argv[sys.argv.index('--')+1:]
out=Path(args[0]);template=Path(args[1]);source=Path(args[2])
repo=next(p for p in Path(__file__).resolve().parents if (p/'Assets/_Game/Resources/ChildhoodIFurniture/MountedFamilyPhoto').is_dir())
out.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.context.preferences.filepaths.save_version=0
# EXACT existing family prints and the approved first-floor walnut atlases.
root=repo/'Assets/_Game'
tex=root/'Resources/ChildhoodIFurniture'
def material(n,rgba,rough=.75):
    m=bpy.data.materials.new(n);m.use_nodes=True;m.diffuse_color=rgba
    bs=m.node_tree.nodes['Principled BSDF'];bs.inputs['Base Color'].default_value=rgba;bs.inputs['Roughness'].default_value=rough
    return m,bs
def textured(n,path,rough=.68):
    m,bs=material(n,(.18,.13,.09,1),rough)
    tx=m.node_tree.nodes.new('ShaderNodeTexImage');tx.image=bpy.data.images.load(str(path));m.node_tree.links.new(tx.outputs['Color'],bs.inputs['Base Color'])
    return m,bs,tx
woods=[]
for src in ['MountedFamilyPhoto','SplitPhotoFrame']:
    w,bs,tx=textured(src+' approved walnut',tex/src/'FrameWalnut.png')
    mul=w.node_tree.nodes.new('ShaderNodeMixRGB');mul.blend_type='MULTIPLY';mul.inputs[0].default_value=1;mul.inputs[2].default_value=(.51,.49,.45,1)
    w.node_tree.links.new(tx.outputs['Color'],mul.inputs[1]);w.node_tree.links.new(mul.outputs['Color'],bs.inputs['Base Color'])
    surf=w.node_tree.nodes.new('ShaderNodeTexImage');surf.image=bpy.data.images.load(str(tex/src/'FrameSurface.png'));surf.image.colorspace_settings.name='Non-Color'
    # Original packed gloss/metal map from approved profile. Read roughness from alpha.
    ra=w.node_tree.nodes.new('ShaderNodeMath');ra.operation='SUBTRACT';ra.inputs[0].default_value=1
    w.node_tree.links.new(surf.outputs['Alpha'],ra.inputs[1]);w.node_tree.links.new(ra.outputs[0],bs.inputs['Roughness'])
    woods.append(w)
paper,_=material('Original faded paper',(.61,.55,.44,1),.88)
oldback,_=material('Original swollen mahogany',(.256,.211,.203,1),.88)
tear,_=material('Original dark tear',(.128,.14,.146,1),.88)
fracture,_=material('Original glass fracture',(.54,.67,.73,1),.88)
photos=[]
for suffix,tint in [('A',(.9607843,.8666667,.62352943,1)),('B',(.8784314,.76862746,.6,1))]:
    p,bs,tx=textured('Original Family Photograph '+suffix,root/'Art/Textures'/('Family Photograph '+suffix+'.png'),.88)
    mul=p.node_tree.nodes.new('ShaderNodeMixRGB');mul.blend_type='MULTIPLY';mul.inputs[0].default_value=1;mul.inputs[2].default_value=tint
    p.node_tree.links.new(tx.outputs['Color'],mul.inputs[1]);p.node_tree.links.new(mul.outputs['Color'],bs.inputs['Base Color'])
    photos.append(p)
# All 28 frame backs are .74 x .94 x .062 m, before their original authored pose.
# Local Unity (X,Y,Z) to Blender (X,Y,Z) = (X,Z,Y).
# Outer outline fits that same nominal slot; both profiles leave a .632 x .832 m aperture.
profile=[(.003,.004,1),(.009,.001,0),(.022,0,1),(.033,.001,0),(.042,.003,1),(.049,.005,0),
         (.050,.010,2),(.045,.012,0),(.042,.014,1),(.050,.018,0),(.056,.026,2),(.062,.029,1),
         (.063,.035,0),(.057,.039,0),(.053,.042,2),(.052,.054,1),(.042,.054,1),(.034,.051,1),(.004,.045,1)]
atlas=lambda t,u,v:((t%4+.035+.93*u)/4,(t//4+.035+.93*v)/2)
def perimeter(rx,rz,r,steps=6):
    pts=[]
    for sx,sz,offset in [(1,1,0),(-1,1,90),(-1,-1,180),(1,-1,270)]:
        for j in range(steps+1):
            a=math.radians(offset+j*90/steps)
            pts.append((sx*(rx-r)+r*cos(a),sz*(rz-r)+r*sin(a)))
    return pts
def rim(offset,style,variant,name):
    mat=woods[style];N=28
    rings=[perimeter(.37-d,.47-d,max(.002,.012-d*.18),6) for yy,d,t in profile]
    verts=[];faces=[];tiles=[];side_uv=[]
    if variant==0:
        ranges=[list(range(N+1))]
    else:
        # Split in two near-opposite rounded corners; retain all photograph geometry.
        ranges=[list(range(3,17)),list(range(17,31))]
    for si,arc in enumerate(ranges):
        start=len(verts);L=len(arc)
        for k,(depth,d,tile) in enumerate(profile):
            for j,idx in enumerate(arc):
                depth=profile[k][0]
                x,z=rings[k][idx%N]
                if variant==0:
                    # Slight swelling in the damp lower left lip, not a random twist.
                    pull=.006*(1+sin(z*12+1.4))*abs(x)/.37
                    depth=depth+pull*.45
                else:
                    # Decayed L join shifted only in depth plus a small splinter bevel.
                    depth=depth+(.005 if si==0 else -.003)*(1-2*abs(j/(L-1)-.5))
                    # Pull the two L pieces away from both mating corners by 15-24 mm.
                    # Taper the displaced end over the next two profile stations,
                    # and reveal a jagged timber cross-section instead of a decal.
                    if j<3:
                        f=(1-j/3)
                        x-=math.copysign(f*(.023+.0025*sin(k*2.7+si)),x)
                        z*=1-.008*f
                    if j>=L-3:
                        f=(1-(L-1-j)/3)
                        z-=math.copysign(f*(.024+.003*cos(k*1.1+si)),z)
                        x*=1-.008*f
                    depth += (.002 if si==0 else -.0025)*sin(j*pi/(L-1))
                verts.append((offset+x,-.031-depth*.64,z+.67))
        n=len(profile)
        for k in range(n):
            kk=(k+1)%n
            for j in range(L-1):
                faces.append((start+k*L+j,start+k*L+j+1,start+kk*L+j+1,start+kk*L+j));tiles.append(profile[k][2])
                # Continuous grain along each rail; one quad has two UV coordinates for the groove.
                # Map texture to rail-length direction by actual rail position.
                side_uv.append([(j/L,k/n),((j+1)/L,k/n),((j+1)/L,(k+1)/n),(j/L,(k+1)/n)])
        if variant:
            for j in (0,L-1):
                faces.append(tuple(start+k*L+j for k in reversed(range(n))) if j==0 else tuple(start+k*L+j for k in range(n)));tiles.append(2)
                side_uv.append([((profile[k][1]/.06),profile[k][0]/.07) for k in (reversed(range(n)) if j==0 else range(n))])
    data=bpy.data.meshes.new(name);data.from_pydata(verts,[],faces);data.update();ob=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(ob);data.materials.append(mat)
    if variant==0:
        # Weld perimeter seam where the closing loop repeats the first position.
        bm=bmesh.new();bm.from_mesh(data);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.000001);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(data);bm.free()
    else:
        bm=bmesh.new();bm.from_mesh(data);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(data);bm.free()
    uv=data.uv_layers.new(name='Walnut')
    for pg in data.polygons:
        tile=tiles[min(pg.index,len(tiles)-1)]
        for li in pg.loop_indices:
            x,y,z=data.vertices[data.loops[li].vertex_index].co;x-=offset;z-=.67
            if abs(x)/.37>abs(z)/.47:u,v=(z+.47)/.94,(y+.08)/.05
            else:u,v=(x+.37)/.74,(y+.08)/.05
            uv.data[li].uv=atlas(tile,max(0,min(1,u)),max(0,min(1,v)))
    return ob
def slab(name,dx,px,z,depth,dims,rz,mat,img=False):
    # Recreate the original siblings without exchanging or editing them.
    x=dx+px; y=-depth; z+=.67
    if img:
        w,h,d=dims
        vv=[(x-w/2,y-d/2,z-h/2),(x+w/2,y-d/2,z-h/2),(x+w/2,y-d/2,z+h/2),(x-w/2,y-d/2,z+h/2)]
        m=bpy.data.meshes.new(name);m.from_pydata(vv,[],[(0,1,2,3)]);m.update()
        o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);m.materials.append(mat);uv=m.uv_layers.new(name='Exact source photo UV')
        for li,a in enumerate([(0,0),(1,0),(1,1),(0,1)]):uv.data[li].uv=a
        return
    bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z));o=bpy.context.object;o.name=name;o.dimensions=(dims[0],dims[2],dims[1]);o.rotation_euler[1]=-math.radians(rz);o.data.materials.append(mat)
def original_siblings(x,photo):
    slab('Existing old backing only',x,0,0,0,(.74,.94,.062),-1,oldback)
    slab('Original paper border',x,.007,.015,.039,(.655,.84,.022),0,paper)
    slab('Original family photograph (unaltered)',x,.009,.033,.054,(.56,.68,.009),0,photo,True)
    slab('Original tear through the print',x,-.06,.018,.064,(.596,.039,.009),-28,tear)
    slab('Original missing print at edge',x,.201,-.22,.065,(.188,.24,.011),11,paper)
    for i,(px,z,rz,dep) in enumerate([(-.16,.12,36,.067),(.066,-.036,65,.067),(.076,.26,-49,.068)]):
        slab('Original glass fracture '+str(i),x,px,z,dep,(.175,.012,.007),rz,fracture)
for x,style,variant in [(-.535,0,0),(.535,1,1)]:
    original_siblings(x,photos[style]);rim(x,style,variant,'A - swollen profiled walnut' if style==0 else 'B - split and slipped corner joints')
# Create the two native, normalized Unity visual meshes. The existing per-room
# backing transforms (.74,.94,.062 and -1 degree) and every photograph sibling
# remain byte-identical. Unity parent-space -> serialized local space is R^-1 then S^-1.
import struct,re,json
from mathutils import Matrix
bpy.context.view_layer.update()
base=template.read_text(encoding='utf-8-sig')
backs=sorted([o for o in bpy.data.objects if o.name.startswith('Existing old backing only')],key=lambda o:o.location.x)
assert len(backs)==2
scale=Vector((.74,.94,.062))
rot_inv=Matrix.Rotation(math.radians(1),3,'Z')
def uvect(v):return Vector((v.x,v.z,v.y))
def convert_position(v,offset):
    v=uvect(v-Vector((offset,0,.67)));v=rot_inv@v
    return tuple(v[i]/scale[i] for i in range(3))
def convert_normal(v):
    v=rot_inv@uvect(v);return Vector(tuple(v[i]*scale[i] for i in range(3))).normalized()
def fmt(x):return format(x,'.9g')
def fmt_vec(x):return '{x: %s, y: %s, z: %s}'%tuple(fmt(v) for v in x)
def aabb(vertices):
    lo=[min(a[i] for a in vertices) for i in range(3)];hi=[max(a[i] for a in vertices) for i in range(3)]
    center=fmt_vec([(a+b)/2 for a,b in zip(lo,hi)]);extent=fmt_vec([(b-a)/2 for a,b in zip(lo,hi)])
    return center,extent,lo,hi
def bake(name,parts,offset):
    verts=[];indices=[];subs=[]
    for o in parts:
        d=o.data;d.calc_loop_triangles()
        startv=len(verts);starti=len(indices);keys={};nw=o.matrix_world.to_3x3().inverted().transposed()
        for tri in d.loop_triangles:
            if tri.area<=1e-10:continue
            # Blender x,z,y axis conversion changes handedness; reverse loops.
            for l in reversed(tri.loops):
                p=convert_position(o.matrix_world@d.vertices[d.loops[l].vertex_index].co,offset)
                n=convert_normal(nw@d.corner_normals[l].vector)
                uv=d.uv_layers.active.data[l].uv if d.uv_layers.active else (0.,0.)
                v=tuple(round(float(x),8) for x in (*p,*n,*uv))
                if v not in keys:keys[v]=len(verts);verts.append(v)
                indices.append(keys[v])
        assert len(verts)>startv and len(indices)>starti
        center,extent,lo,hi=aabb(verts[startv:])
        subs.append((startv,len(verts)-startv,starti,len(indices)-starti,center,extent))
    assert len(verts)<65536 and len(indices)%3==0 and set(indices)==set(range(len(verts)))
    bad=0
    for i in range(0,len(indices),3):
        a,b,c=[verts[indices[i+j]] for j in range(3)]
        g=(Vector(b[:3])-Vector(a[:3])).cross(Vector(c[:3])-Vector(a[:3]))
        avg=Vector(a[3:6])+Vector(b[3:6])+Vector(c[3:6])
        if g.normalized().dot(avg.normalized())<-.04:bad+=1
    assert bad/(len(indices)/3)<.03,(name,bad)
    center,extent,lo,hi=aabb(verts)
    text=base
    def line(key,v):
        nonlocal text
        text,n=re.subn(r'(?m)^([ ]*'+re.escape(key)+r':).*$',lambda m:m.group(1)+' '+str(v),text,count=1);assert n,key
    line('m_Name',name);line('m_VertexCount',len(verts));line('m_DataSize',len(verts)*32)
    line('_typelessdata',b''.join(struct.pack('<8f',*a) for a in verts).hex())
    line('m_IndexBuffer',struct.pack('<%dH'%len(indices),*indices).hex())
    submesh=''
    lod=''
    for sv,nv,si,ni,c,e in subs:
        submesh+=f'  - serializedVersion: 2\n    firstByte: {2*si}\n    indexCount: {ni}\n    topology: 0\n    baseVertex: 0\n    firstVertex: {sv}\n    vertexCount: {nv}\n    localAABB:\n      m_Center: {c}\n      m_Extent: {e}\n'
        lod+='    - serializedVersion: 2\n      m_Levels:\n      - serializedVersion: 1\n        m_IndexStart: 0\n        m_IndexCount: 0\n'
    text=re.sub(r'(?ms)(^  m_SubMeshes:\n).*?(?=^  m_Shapes:)',lambda m:m.group(1)+submesh,text,count=1)
    text=re.sub(r'(?m)^    m_Center:.*$','    m_Center: '+center,text)
    text=re.sub(r'(?m)^    m_Extent:.*$','    m_Extent: '+extent,text)
    text=re.sub(r'(?ms)(^    m_SubMeshes:\n).*\Z',lambda m:m.group(1)+lod,text)
    (out/(name+'.asset')).write_text(text,encoding='utf8')
    return {'mesh':name,'vertices':len(verts),'triangles':len(indices)//3,'normalWindingMismatch':bad,'normalizedBounds':[lo,hi],'subMeshes':len(subs)}
models=[bake('FrameProfileA',[backs[0],bpy.data.objects['A - swollen profiled walnut']],-.535),bake('FrameProfileB',[backs[1],bpy.data.objects['B - split and slipped corner joints']],.535)]
source.mkdir(parents=True,exist_ok=True);(source/'NativeMeshStats.json').write_text(json.dumps(models,indent=2),encoding='utf8')
# Editable art source incl matching old photo samples. No lighting/camera in this asset file.
for im in bpy.data.images:
    if im.source=='FILE':im.pack()
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(source/'FrameProfiles.blend'))
print(models)
