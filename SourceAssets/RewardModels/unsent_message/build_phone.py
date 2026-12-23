"""UNSENT MESSAGE — tactile early-2000s candybar handset, FAMILY PORTRAIT.
Blender 4.3; front faces -Y after final tilt, Unity +Z at FBX export.
No new plot text or brands. Original geometry, texture atlas and LCD icon.
"""
from pathlib import Path
import math, struct, zlib
import bpy, bmesh, numpy as np
from mathutils import Vector, Matrix
from math import sin, cos, pi, tau, exp
ROOT=Path(__file__).resolve().parents[3];OUT=ROOT/'Assets/_Game/Resources/RewardModels/unsent_message'
OUT.mkdir(exist_ok=True,parents=True);bpy.ops.wm.read_factory_settings(use_empty=True)
def png(path,arr):
    def chunk(tag,data):
        return struct.pack('>I',len(data))+tag+data+struct.pack('>I',zlib.crc32(tag+data)&0xffffffff)
    rows=arr[::-1].astype(np.uint8);h,w,c=rows.shape
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\0'+row.tobytes() for row in rows),9))+chunk(b'IEND',b''))
# 4 original worn surface swatches: muted green enamel, faded nickel, old
# handset plastic and dark liner. Marks sit along edges and cast-metal pores.
N=256; yy,xx=np.mgrid[:N,:N];u=(xx+.5)/N;v=(yy+.5)/N;atlas=np.zeros((N*2,N*2,3))
for i,base in enumerate([[89,81,73],[152,145,128],[54,54,51],[30,31,29]]):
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
    if i==1:
        col+=(2*np.sin(tau*v*78)+1.2*np.sin(tau*(u*2+v*149)))[:,:,None]
        # Fine directional pocket abrasion on the silvery face; mostly at the bottom rim.
        for cx0,cy0,theta in [(.056,.20,.64),(.088,.23,.61),(.89,.81,-.40),(.91,.78,-.31),(.28,.047,.18),(.39,.039,.19)]:
            dx=u-cx0;dy=v-cy0;along=dx*cos(theta)+dy*sin(theta);across=dx*sin(theta)-dy*cos(theta)
            mark=exp(-0.2)*np.exp(-(across/.003)**2-(along/.031)**2)
            col-=mark[:,:,None]*[12,11,8]
    if i==2:col+=5*np.sin(tau*(u*4.1+v*1.3+2*np.sin(tau*(v*1.2+u*.44))))[:,:,None]
    atlas[i//2*N:(i//2+1)*N,i%2*N:(i%2+1)*N]=np.clip(col,0,255)
png(OUT/'PhonePlastic.png',atlas)
def srgb(a):return a/12.92 if a<=.04045 else ((a+.055)/1.055)**2.4
def mat(name,color,rough,metal=0,tex=None,em=None):
    m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(*map(srgb,color),1)
    p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=m.diffuse_color;p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal
    if tex:
        t=m.node_tree.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(OUT/tex),check_existing=True);m.node_tree.links.new(t.outputs['Color'],p.inputs['Base Color'])
    if em:p.inputs['Emission Color'].default_value=(*em,1);p.inputs['Emission Strength'].default_value=1
    return m
shell=mat('FP_Unsent_Shell',(1,1,1),.54,tex='PhonePlastic.png')
face=mat('FP_Unsent_Bezel',(1,1,1),.48,.10,tex='PhonePlastic.png')
rub=mat('FP_Unsent_Rubber',(1,1,1),.82,tex='PhonePlastic.png')
lcd=mat('FP_Unsent_LCD',(1,1,1),.81,tex='MonochromeLCD.png')
keys=mat('FP_Unsent_Keys',(1,1,1),.77,tex='KeyLegends.png')
edge=mat('FP_Unsent_Earphone',(1,1,1),.50,.25,tex='PhonePlastic.png')
glass=mat('FP_Unsent_Glass',(.82,.88,.84),.36)
p=glass.node_tree.nodes.get('Principled BSDF');p.inputs['Alpha'].default_value=.06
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
# The candybar outline is softly sculpted, with narrower waist near the keypad,
# rounded head and sloping chin; it is not a bevelled rectangle.
outline=[(-.104,.261),(-.137,.246),(-.150,.210),(-.149,.148),(-.144,.072),(-.137,.002),(-.139,-.086),
    (-.145,-.169),(-.137,-.239),(-.107,-.270),(-.044,-.277),(.032,-.277),(.098,-.268),
    (.135,-.242),(.146,-.182),(.141,-.105),(.136,-.022),(.143,.065),(.151,.140),
    (.152,.211),(.134,.249),(.103,.263),(.038,.267),(-.040,.269)]
def outline_spline(P,subdiv=4):
    q=[Vector((x,y,0)) for x,y in P];out=[]
    for i in range(len(q)):
        a,b,c,d=[q[(i+j)%len(q)] for j in (-1,0,1,2)]
        for k in range(subdiv):
            t=k/subdiv;out.append(((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t)*.5)
    return out+[out[0]]
outline=outline_spline(outline,3)
def shell_piece(name,prof,zone,mt,shift=(0,0)):
    rows=[];uvs=[]
    for j,(sx,sy,z) in enumerate(prof):
        row=[];tex=[]
        for i,p in enumerate(outline):
            x=sx*p.x+shift[0];y=sy*p.y+shift[1]
            # Tiny material wear at corners, not a huge change to hand-feel.
            zz=z+.0023*cos(pi*p.y/.27)*sin(pi*p.x/.16)
            row.append((x,y,zz));tex.append(uv(zone,i/(len(outline)-1),j/max(1,len(prof)-1)))
        rows.append(row);uvs.append(tex)
    ob=rings(name,rows,uvs,mt,True)
    for f in ob.data.polygons:
        if len(f.vertices)>4:
            for li in f.loop_indices:
                p=ob.data.vertices[ob.data.loops[li].vertex_index].co
                ob.data.uv_layers.active.data[li].uv=uv(zone,.5+p.x/.325,.5+p.y/.57)
    return ob
shell_piece('Molded rear case and grip',[(.81,.94,-.075),(.93,.975,-.071),(.985,.993,-.061),(1,1,-.040),
    (1,1,-.018),(.99,.996,.003),(.936,.982,.011)],0,shell)
shell_piece('Dark shell join',[(.98,.99,.001),(1,1,.005),(.99,.995,.012),(.974,.991,.016)],3,rub)
shell_piece('Original thick front half',[(.976,.989,.011),(1,1,.022),(.994,.997,.039),(.978,.988,.052),
    (.952,.977,.064),(.916,.960,.068)],0,shell)
shell_piece('Faded shaped silver fascia',[(.90,.938,.058),(.936,.947,.064),(.940,.955,.071),(.927,.946,.078),(.900,.927,.081)],1,face,shift=(0,.002))
# The rear battery door sits within the plastic rather than floating off its back.
case('Rear battery door',.104,.185,0,-.041,[(.96,-.079),(1,-.076),(.99,-.070),(.95,-.065)],0,shell,rc=.030)
case('Battery latch',.043,.010,0,.137,[(.95,-.080),(1,-.077),(.95,-.072)],3,rub,rc=.007)
# Recessed LCD stack: dark grommet, real green pixel panel and protective thin lens.
case('Soft dark display gasket',.126,.090,0,.123,[(.96,.080),(1,.084),(1,.097),(.97,.103),(.935,.105)],3,rub,rc=.014)
screen=case('Inset monochrome LCD',.113,.076,0,.123,[(.96,.102),(1,.105),(1,.108)],None,lcd,rc=.006)
for f in screen.data.polygons:
    for li in f.loop_indices:
        p=screen.data.vertices[screen.data.loops[li].vertex_index].co
        screen.data.uv_layers.active.data[li].uv=(.5+p.x/.226,.5+(p.y-.123)/.152)
lens=case('Separate faintly reflective screen lens',.115,.078,0,.123,[(.97,.109),(1,.111),(1,.113),(.985,.114)],None,glass,rc=.007)
# Outer speaker grille is a pressed insert with four real oblong slots. One slot
# loses a small corner, but a separate backing prevents any floating void in the shell.
case('Dark receiver backing',.060,.019,0,.229,[(.95,.080),(1,.083),(.98,.088)],3,rub,rc=.008)
grille=case('Small recessed ear speaker plate',.064,.024,0,.229,[(.96,.087),(1,.090),(1,.099),(.985,.102)],1,edge,rc=.010)
for slot in range(3):
    cy=.217+slot*.011
    # Uneven upper slot and shortened edge recall a cracked old plastic speaker grille.
    xx=.003 if slot==2 else 0;size=.049 if slot!=2 else .044
    cut=case('Cutter',size,.0035,xx,cy,[(1,.083),(1,.115)],None,edge,rc=.0034,keep=False)
    m=grille.modifiers.new('Physical speaker slot','BOOLEAN');m.operation='DIFFERENCE';m.solver='EXACT';m.object=cut
    bpy.context.view_layer.objects.active=grille;bpy.ops.object.modifier_apply(modifier=m.name);bpy.data.objects.remove(cut,do_unlink=True)
# One damaged bridge between the two upper speaker slots. The chipped edge is
# a small true opening, not a painted line on the grille.
cut=case('Temporary damaged ridge cutter',.0053,.008,.040,.2335,[(1,.083),(1,.117)],None,edge,rc=.0030,keep=False)
m=grille.modifiers.new('Chipped upper ridge','BOOLEAN');m.operation='DIFFERENCE';m.solver='EXACT';m.object=cut
bpy.context.view_layer.objects.active=grille;bpy.ops.object.modifier_apply(modifier=m.name);bpy.data.objects.remove(cut,do_unlink=True)
for f in grille.data.polygons:
    for i in f.loop_indices:
        p=grille.data.vertices[grille.data.loops[i].vertex_index].co;grille.data.uv_layers.active.data[i].uv=uv(1,.5+p.x/.128,.5+(p.y-.229)/.048)
# Original ergonomic keys: a soft directional rocker between oblong call/end pads.
case('Navigator bezel',.054,.031,0,.016,[(.95,.08),(1,.084),(1,.095),(.97,.100)],3,rub,rc=.019)
lathe('Round center navigation rocker',0,.016,[(.034,.095),(.037,.099),(.036,.105),(.030,.112),(.001,.114)],face,1,n=24,yscale=.74,cap=True)
for x,sgn in [(-.090,-1),(.090,1)]:
    button=case('Call or hang up pad',.036,.022,x,.010,[(.92,.080),(1,.084),(1,.096),(.93,.104)],2,rub,rc=.010)
    rot=Matrix.Translation((x,.01,0))@Matrix.Rotation(sgn*math.radians(7),4,'Z')@Matrix.Translation((-x,-.01,0));button.data.transform(rot)
    # A short bent sliver of colored plastic, glyph-like rather than text.
    mt=mat('FP_Unsent_Green' if sgn==-1 else 'FP_Unsent_Red',(.36,.52,.33) if sgn==-1 else (.56,.23,.17),.64)
    wire('Color-coded call symbol',[(x-.012,.009,.104),(x-.008,.013,.105),(x+.008,.013,.105),(x+.012,.009,.104)],.0026,mt,None,sides=6)
# Physical numeric keypad with recessed ridges between the individual molded keys.
case('Recessed rubber keypad bed',.126,.112,0,-.133,[(.96,.075),(1,.080),(1,.085),(.97,.087)],3,rub,rc=.020)
for row in range(4):
    for col in range(3):
        x=(col-1)*.075;y=-.058-row*.053
        # Slight arcs on each key, worn center and individually beveled rim.
        width=.033-.002*(row==3);height=.019+.001*(row==0)
        ob=case('Soft tactile numeric key',width,height,x,y,[(.94,.085),(1,.091),(1,.098),(.98,.104),(.88,.111),(.80,.113)],None,keys,rc=.008)
        for f in ob.data.polygons:
            for i in f.loop_indices:
                p=ob.data.vertices[ob.data.loops[i].vertex_index].co
                u=.5+(p.x-x)/(width*2);v=.5+(p.y-y)/(height*2)
                ob.data.uv_layers.active.data[i].uv=((col+.035+.930*u)/3,(3-row+.035+.930*v)/4)
        # Button lettering follows the same tilted physical key geometry.
        rot=Matrix.Translation((x,y,0))@Matrix.Rotation(math.radians((col-1)*(5-row*.6)),4,'Z')@Matrix.Translation((-x,-y,0));ob.data.transform(rot)
# Tiny microphone hole in lower chin, and socket cavity.
lathe('Microphone mouth opening rim',.085,-.252,[(.007,.064),(.009,.067),(.008,.075),(.004,.077),(.004,.071),(.007,.064)],rub,3,n=16)
# Worn top-right strap eyelet: actual closed opening and one continuous woven loop.
lathe('Carry eyelet collar',.119,.247,[(.018,-.003),(.020,.007),(.018,.014),(.011,.014),(.010,.004),(.018,-.003)],edge,1,n=20)
path=spline([(.119,.249,-.005),(.144,.267,-.013),(.156,.290,-.017),(.142,.316,-.019),(.112,.324,-.016),
    (.085,.300,-.010),(.090,.277,-.005),(.110,.250,-.003),(.119,.249,-.005)],4)
wire('Worn carrying strap loop',path,.0065,rub,3,sides=8)
# Join a single game render mesh and bake the face into the high-camera orientation.
bpy.ops.object.select_all(action='DESELECT')
for ob in obs:ob.select_set(True)
bpy.context.view_layer.objects.active=obs[0];bpy.ops.object.join();o=bpy.context.object
o.name='Unsent_Message';o.data.name='OldCandybarHandset'
o.data.transform(Matrix.Translation((0,0,-.008))@Matrix.Rotation(math.radians(25),4,'X')@Matrix.Rotation(math.radians(-8),4,'Z'))
# Explicit beauty triangulation of planar boolean-cut ngon surfaces avoids
# retaining degenerate triangles on the perforation walls after FBX conversion.
bm=bmesh.new();bm.from_mesh(o.data)
bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4],quad_method='BEAUTY',ngon_method='BEAUTY')
bm.to_mesh(o.data);bm.free();o.data.update();o.data.calc_loop_triangles()
assert all(t.area>=1e-12 for t in o.data.loop_triangles)
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},
    axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',
    use_mesh_modifiers=True,bake_anim=False,path_mode='STRIP',add_leaf_bones=False,embed_textures=False)
print('Unsent Message:',len(o.data.loop_triangles),'tris',o.dimensions[:])
