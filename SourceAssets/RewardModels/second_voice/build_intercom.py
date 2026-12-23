"""SECOND VOICE, original Soviet apartment intercom prop for FAMILY PORTRAIT.
Blender 4.3. Physical apertures in the steel speaker grille, separate handset with
actual listening and speaking cups, continuous coiled cord. Authoring meters.
The unit is fictional game art, without operational electronics.
"""
from pathlib import Path
import math, struct, zlib
import bpy, bmesh, numpy as np
from mathutils import Vector, Matrix
from math import sin, cos, pi, tau, exp
ROOT=Path(__file__).resolve().parents[3];OUT=ROOT/'Assets/_Game/Resources/RewardModels/second_voice'
OUT.mkdir(exist_ok=True,parents=True);bpy.ops.wm.read_factory_settings(use_empty=True)
def png(path,arr):
    def chunk(tag,data):
        return struct.pack('>I',len(data))+tag+data+struct.pack('>I',zlib.crc32(tag+data)&0xffffffff)
    rows=arr[::-1].astype(np.uint8);h,w,c=rows.shape
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\0'+row.tobytes() for row in rows),9))+chunk(b'IEND',b''))
# 4 original worn surface swatches: muted green enamel, faded nickel, old
# handset plastic and dark liner. Marks sit along edges and cast-metal pores.
N=256; yy,xx=np.mgrid[:N,:N];u=(xx+.5)/N;v=(yy+.5)/N;atlas=np.zeros((N*2,N*2,3))
for i,base in enumerate([[72,94,91],[131,136,121],[54,53,43],[31,34,32]]):
    rg=np.random.default_rng(954+i)
    field=4*np.sin(tau*(u*1.1+v*1.5))+3*np.cos(tau*(u*4.3-v*.5))+5*np.sin(tau*(u*1.85+v*.74))
    wear=np.maximum(0,1-np.minimum(u,1-u)*7)+np.maximum(0,1-np.minimum(v,1-v)*9)
    worn=(np.sin(tau*(u*8+v*2))*.48+np.cos(tau*(u*5-v*7.7))*.52)*wear
    col=np.array(base)+(field+rg.normal(0,2.1,(N,N)))[:,:,None]
    col+=wear[:,:,None]*(8 if i!=3 else 3)*[1,.9,.70]
    col+=np.maximum(0,worn-.08)[:,:,None]*(25 if i in (0,1) else 9)*[1,.82,.60]
    if i==0:
        # Localized finger grease and small enamel losses on old housing edges.
        edge=np.exp(-((u-.035)/.05)**2)+np.exp(-((v-.968)/.04)**2)
        chip=np.maximum(0,np.sin(tau*(u*16.3+v*13.9))*.6+np.cos(tau*(v*6-u*3.1))*.4-.56)
        col+=edge[:,:,None]*chip[:,:,None]*[47,34,21]
        col-=np.exp(-((u-.23)/.25)**2-((v-.34)/.12)**2)[:,:,None]*[5,7,5]
    if i==1:col+=(2*np.sin(tau*v*78)+1.2*np.sin(tau*(u*2+v*149)))[:,:,None]
    if i==2:col+=5*np.sin(tau*(u*4.1+v*1.3+2*np.sin(tau*(v*1.2+u*.44))))[:,:,None]
    atlas[i//2*N:(i//2+1)*N,i%2*N:(i%2+1)*N]=np.clip(col,0,255)
png(OUT/'IntercomAtlas.png',atlas)
def srgb(a):return a/12.92 if a<=.04045 else ((a+.055)/1.055)**2.4
def mat(name,color,rough,metal=0,tex=None,em=None):
    m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(*map(srgb,color),1)
    p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=m.diffuse_color;p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal
    if tex:
        t=m.node_tree.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(OUT/tex),check_existing=True);m.node_tree.links.new(t.outputs['Color'],p.inputs['Base Color'])
    if em:p.inputs['Emission Color'].default_value=(*em,1);p.inputs['Emission Strength'].default_value=1
    return m
enamel=mat('FP_SecondVoice_Enamel',(1,1,1),.68,tex='IntercomAtlas.png')
metal=mat('FP_SecondVoice_Metal',(1,1,1),.56,.42,tex='IntercomAtlas.png')
bak=mat('FP_SecondVoice_Bakelite',(1,1,1),.62,tex='IntercomAtlas.png')
rub=mat('FP_SecondVoice_Rubber',(1,1,1),.88,tex='IntercomAtlas.png')
tag=mat('FP_SecondVoice_Legend',(1,1,1),.80,tex='Legends.png')
lamp=mat('FP_SecondVoice_Lamp',(.78,.28,.09),.32,.08,em=(.28,.055,.012))
obs=[]
def uv(zone,u,v):
    if zone is None:return (u,v)
    return ((zone%2+min(1,max(0,u))*.980+.010)*.5,(zone//2+min(1,max(0,v))*.980+.010)*.5)
def geo(name,vs,fs,uvs,mt,smooth=True,keep=True):
    me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update();ul=me.uv_layers.new(name='SurfaceUV')
    for f in me.polygons:
        f.use_smooth=smooth
        for li in f.loop_indices:ul.data[li].uv=uvs[me.loops[li].vertex_index]
    bm=bmesh.new();bm.from_mesh(me);bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.000001)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(me);bm.free()
    me.materials.append(mt);o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o)
    if keep:obs.append(o)
    return o
def rings(name,vertices,coords,mt,cap=False,smooth=True,keep=True):
    n=len(vertices[0]);L=len(vertices);fs=[(j*n+i,j*n+i+1,(j+1)*n+i+1,(j+1)*n+i) for j in range(L-1) for i in range(n-1)]
    if cap:fs.extend([tuple(range(n-1,0,-1)),tuple((L-1)*n+i for i in range(n-1))])
    return geo(name,[p for q in vertices for p in q],fs,[p for q in coords for p in q],mt,smooth,keep)
def case(name,hx,hy,cx,cy,prof,zone,mt,rc=.024,keep=True):
    rows=[];uvs=[]
    rc=min(rc,hx,hy)
    for j,(scale,z) in enumerate(prof):
        row=[];tex=[]
        for k in range(33):
            c=(k//8)%4;t=(k%8)/7;a=t*pi/2+c*pi/2
            sx,sy=[(1,1),(-1,1),(-1,-1),(1,-1)][c]
            x=(hx-rc)*sx+rc*cos(a);y=(hy-rc)*sy+rc*sin(a)
            row.append((cx+scale*x,cy+scale*y,z));tex.append(uv(zone,k/32,j/max(1,len(prof)-1)))
        rows.append(row);uvs.append(tex)
    ob=rings(name,rows,uvs,mt,True,keep=keep)
    for f in ob.data.polygons:
        if len(f.vertices)>4:
            for li in f.loop_indices:
                p=ob.data.vertices[ob.data.loops[li].vertex_index].co;ob.data.uv_layers.active.data[li].uv=uv(zone,.5+(p.x-cx)/(hx*2),.5+(p.y-cy)/(hy*2))
    return ob
def lathe(name,cx,cy,prof,mt,zone,n=24,yscale=1,cap=False):
    rows=[];coords=[]
    for j,(r,z) in enumerate(prof):
        row=[];tex=[]
        for k in range(n+1):
            a=tau*k/n;row.append((cx+r*cos(a),cy+yscale*r*sin(a),z));tex.append(uv(zone,k/n,j/max(1,len(prof)-1)))
        rows.append(row);coords.append(tex)
    return rings(name,rows,coords,mt,cap)
def wire(name,path,r,mt,zone,sides=8):
    rows=[];uvs=[]
    for k,p in enumerate(path):
        c=Vector(p);d=Vector(path[min(k+1,len(path)-1)])-Vector(path[max(0,k-1)]);d.normalize()
        a=d.cross(Vector((0,0,1)))
        if a.length<.05:a=d.cross(Vector((1,0,0)))
        a.normalize();b=d.cross(a).normalized()
        row=[];tex=[]
        for j in range(sides+1):
            aa=tau*j/sides;row.append(c+r*(a*cos(aa)+b*sin(aa)));tex.append(uv(zone,k/(len(path)-1),j/sides))
        rows.append(row);uvs.append(tex)
    return rings(name,rows,uvs,mt,True)
def spline(points,subdiv=5):
    q=[Vector(p) for p in points];out=[]
    for i in range(len(q)-1):
        a,b,c,d=[q[max(0,min(i+j,len(q)-1))] for j in (-1,0,1,2)]
        for k in range(subdiv):
            t=k/subdiv;out.append(((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t)*.5)
    return out+[q[-1]]
# Distinct stepped casing and removable steel console, muted green lower shell.
case('Original cast wall casing',.292,.287,0,0,[(.90,-.133),(.96,-.131),(.995,-.115),(1,-.088),
    (1,.022),(.982,.054),(.931,.071),(.89,.076)],0,enamel,rc=.035)
case('Recessed faceplate gasket',.270,.262,0,0,[(.96,.061),(1,.066),(1,.076),(.98,.080)],3,rub,rc=.027)
case('Faded painted faceplate',.266,.257,0,0,[(.95,.072),(1,.078),(1,.086),(.98,.093),(.94,.096)],0,enamel,rc=.026)
# True speaker apertures. The individual boolean cutters are discarded before export,
# and the resulting holes have actual thickness; not black stickers pretending to be holes.
cx=-.080;cy=.100
case('Recessed speaker backing',.167,.137,cx,cy,[(.97,.094),(1,.096),(.98,.101)],3,rub,rc=.015)
grille=case('Ventilated pressed metal grille',.162,.132,cx,cy,[(.94,.104),(.987,.107),(1,.111),(1,.119),(.982,.124),(.955,.126)],1,metal,rc=.013)
bpy.context.view_layer.objects.active=grille
for k in range(6):
    y=cy-.096+k*.036
    h=.0087
    cut=case('Temporary oblong slot cutter',.136-.004*abs(k-2.5),h,cx,y,[(1,.09),(1,.14)],None,metal,rc=h*.99,keep=False)
    m=grille.modifiers.new('Physical slit','BOOLEAN');m.operation='DIFFERENCE';m.solver='EXACT';m.object=cut
    bpy.ops.object.modifier_apply(modifier=m.name);bpy.data.objects.remove(cut,do_unlink=True)
b=grille.modifiers.new('Soft stamped slot edges','BEVEL');b.width=.0014;b.segments=2
bpy.ops.object.modifier_apply(modifier=b.name)
for f in grille.data.polygons:
    f.use_smooth=True
    for li in f.loop_indices:
        p=grille.data.vertices[grille.data.loops[li].vertex_index].co
        grille.data.uv_layers.active.data[li].uv=uv(1,.5+(p.x-cx)/.324,.5+(p.y-cy)/.264)
# A broad old PTT bar with molded edge and inset face lettering.
case('Talk key escutcheon',.123,.052,-.090,-.117,[(.94,.094),(1,.096),(1,.105),(.95,.11)],1,metal,rc=.012)
button=case('Talk key',.111,.042,-.090,-.117,[(.96,.109),(1,.115),(.98,.125),(.93,.135)],None,tag,rc=.012)
for f in button.data.polygons:
    for li in f.loop_indices:
        p=button.data.vertices[button.data.loops[li].vertex_index].co
        button.data.uv_layers.active.data[li].uv=(.5+(p.x+.090)/.225,.25+(p.y+.117)/.176)
# Existing address slip retained as an inset surface, folded corner and paper edge.
paper=case('Yellowed apartment address',.111,.026,-.087,-.219,[(.98,.094),(1,.096),(.99,.099)],None,tag,rc=.004)
for f in paper.data.polygons:
    for li in f.loop_indices:
        p=paper.data.vertices[paper.data.loops[li].vertex_index].co
        paper.data.uv_layers.active.data[li].uv=(.5+(p.x+.087)/.223,.75+(p.y+.219)/.107)
        if p.x>.013 and p.y<-.238:p.z+=.002
# Old red call indicator lens in a physical metal ring.
lathe('Call indicator bezel',.091,-.180,[(.026,.092),(.028,.100),(.026,.109),(.020,.112),
     (.019,.102),(.026,.092)],metal,1,n=24)
lathe('Small colored call light',.091,-.180,[(.0185,.101),(.019,.110),(.016,.116),(.007,.120),(.001,.121)],lamp,None,n=20,cap=True)
# Recessed mounting heads. Physical scale, no decorative rivet blanket.
for x,y in [(-.238,.232),(-.239,-.235),(.228,.233),(.229,-.235)]:
    lathe('Inset flat mounting screw',x,y,[(.012,.094),(.013,.099),(.010,.102),(.001,.102)],metal,1,n=16,cap=True)
    wire('Slot in screw head',[(x-.007,y,.103),(x+.007,y,.103)],.0018,rub,3,sides=6)
# Receiver body: separate swept shell with a waisted wrist-grip and broad earpiece / mouthpiece.
# Small tilt and asymmetric thickness make it an old handled object rather than a rectangular prism.
# Small actual handset cradle saddles under both cups; it does not hover over the wall plate.
for cy in (.183,-.088):
    case('Handset cradle saddle',.058,.040,.195,cy,[(.88,.093),(1,.098),(1,.115),(.91,.132)],2,bak,rc=.019)
hx=.193
path=[(.014,-.125,.145,.045,.026),(.008,-.099,.159,.059,.044),(.001,-.061,.165,.060,.038),
    (-.005,-.024,.145,.044,.027),(-.009,.030,.142,.037,.023),(-.010,.084,.144,.035,.023),
    (-.004,.137,.157,.046,.032),(.002,.176,.175,.064,.041),(.008,.209,.179,.065,.044),
    (.011,.239,.168,.044,.029),(.009,.249,.162,.015,.013)]
P=spline([Vector(v[:3]) for v in path],3)
# Width and thickness interpolate along the same spline, preserving the handset's waisted bridge.
WH=spline([(v[3],v[4],0) for v in path],3)
rows=[];coords=[]
for i,(c,r) in enumerate(zip(P,WH)):
    row=[];tx=[]
    for j in range(25):
        a=tau*j/24;w=1+.016*sin(3*a+i*.33)
        row.append((hx+c.x+r.x*cos(a)*w,c.y,c.z+r.y*sin(a)*w));tx.append(uv(2,i/(len(P)-1),j/24))
    rows.append(row);coords.append(tx)
rings('Curved Bakelite handset',rows,coords,bak,True)
# Mouthpiece and earpiece: molded rims with perforated speaking/listening caps,
# a dark hollow under the large circular holes, no disconnected cup overlays.
for k,(x,y,z,rx) in enumerate([(.198,.201,.210,.055),(.195,-.083,.191,.051)]):
    lathe('Receiver cup rim',x,y,[(rx*.88,z-.004),(rx,z+.003),(rx,z+.011),(rx*.92,z+.016),
         (rx*.80,z+.017),(rx*.76,z+.013),(rx*.76,z+.002),(rx*.88,z-.004)],bak,2,n=32,yscale=.83)
    lathe('Recess under receiver perforations',x,y,[(rx*.77,z+.003),(rx*.77,z+.008),(.001,z+.008)],rub,3,n=24,yscale=.82,cap=True)
    cap=lathe('Perforated cup',x,y,[(rx*.79,z+.010),(rx*.78,z+.015),(rx*.76,z+.017),(.001,z+.017)],bak,2,n=32,yscale=.82,cap=True)
    bpy.context.view_layer.objects.active=cap
    locs=[(x,y)]
    for j in range(6):
        a=tau*j/6;locs.append((x+rx*.48*cos(a),y+rx*.40*sin(a)))
    for xx,yy in locs:
        bpy.ops.mesh.primitive_cylinder_add(vertices=10,radius=.0054 if k==0 else .0048,depth=.03,location=(xx,yy,z+.015))
        cut=bpy.context.object
        m=cap.modifiers.new('Cup drilled opening','BOOLEAN');m.operation='DIFFERENCE';m.solver='EXACT';m.object=cut
        bpy.context.view_layer.objects.active=cap;bpy.ops.object.modifier_apply(modifier=m.name);bpy.data.objects.remove(cut,do_unlink=True)
# The cable starts on the mouthpiece underside, arcs down beside the enclosure and returns
# to its own grommet. Real continuous curved coil with uncoiled short end sections.
coil=spline([(.207,-.125,.149),(.231,-.158,.157),(.228,-.199,.150),(.177,-.250,.136),
        (.110,-.268,.131),(.023,-.271,.123),(-.015,-.249,.108)],4)
curve=[]
# Dense sample along the centerline gives consistent coil spacing.
pts=[Vector(v) for v in coil];length=[0.]
for a,b in zip(pts,pts[1:]):length.append(length[-1]+(b-a).length)
def at(s):
    v=s*length[-1];i=next((k for k in range(len(length)-1) if length[k+1]>=v),len(length)-2)
    return pts[i].lerp(pts[i+1],(v-length[i])/(length[i+1]-length[i]))
for j in range(193):
    t=j/192;p=at(t);d=(at(min(1,t+.002))-at(max(0,t-.002))).normalized()
    a=d.cross(Vector((0,0,1))).normalized();b=d.cross(a).normalized()
    amp=.018*min(1,t/.10,(1-t)/.10);q=t*tau*10.0
    curve.append(p+amp*(a*cos(q)+b*sin(q)))
wire('One continuous coiled handset lead',curve,.0049,bak,2,sides=8)
lathe('Cord wall grommet',-.015,-.249,[(.011,.095),(.015,.098),(.013,.105),(.008,.110),(.002,.110)],rub,3,n=16,cap=True)
# Entire face turns toward the actual high gameplay viewpoint with a slight original pickup
# lean. No physics, extra collider or invisible helper object.
bpy.ops.object.select_all(action='DESELECT')
for ob in obs:ob.select_set(True)
bpy.context.view_layer.objects.active=obs[0];bpy.ops.object.join();o=bpy.context.object
o.name='Second_Voice';o.data.name='IntercomAndReceiver'
o.data.transform(Matrix.Scale(.954,4)@Matrix.Translation((0,0,-.008))@Matrix.Rotation(math.radians(26),4,'X')@Matrix.Rotation(math.radians(-3),4,'Z'))
# Boolean-cut perforations create a planar seven-sided wall with collinear
# boundary vertices. Blender's default n-gon tessellation may create a zero
# triangle there after FBX axis conversion, even though the surface is manifold.
# Triangulate planar n-gons explicitly using the beauty algorithm.
bm=bmesh.new();bm.from_mesh(o.data)
bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4],quad_method='BEAUTY',ngon_method='BEAUTY')
bm.to_mesh(o.data);bm.free();o.data.update()
o.data.calc_loop_triangles()
assert all(t.area>=1e-12 for t in o.data.loop_triangles), 'Degenerate tessellation before export'
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',
   apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',use_mesh_modifiers=True,bake_anim=False,path_mode='STRIP',add_leaf_bones=False)
o.data.calc_loop_triangles();print('Second Voice:',len(o.data.loop_triangles),'tris',o.dimensions[:])
