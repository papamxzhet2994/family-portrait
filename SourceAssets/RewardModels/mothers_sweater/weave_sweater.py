"""Original model + knitted-yarn atlas for FAMILY PORTRAIT (Blender 4.3).
blender -b -P SourceAssets/RewardModels/mothers_sweater/weave_sweater.py
Meters. The garment's front angles up toward the production gameplay camera.
"""
from pathlib import Path
import math, struct, zlib
import bpy, bmesh, numpy as np
from mathutils import Vector, Matrix
from math import sin, cos, pi, tau, exp, atan2
ROOT=Path(__file__).resolve().parents[3]
OUT=ROOT/'Assets/_Game/Resources/RewardModels/mothers_sweater'
OUT.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
def png(path,arr):
    def chunk(tag,data):
        return struct.pack('>I',len(data))+tag+data+struct.pack('>I',zlib.crc32(tag+data)&0xffffffff)
    rows=arr[::-1].astype(np.uint8); h,w,c=rows.shape
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\0'+row.tobytes() for row in rows),9))+chunk(b'IEND',b''))
# 4 original textile regions: body with short Fair Isle yoke; sleeves; ribbing; darn.
n=256
yy,xx=np.mgrid[:n,:n]; x=(xx+.5)/n; y=(yy+.5)/n
atlas=np.zeros((n*2,n*2,3))
normals=np.zeros_like(atlas)
for zone in range(4):
    rng=np.random.default_rng(116+zone)
    u= x*(51 if zone==0 else 31 if zone==1 else 28)
    v= y*(49 if zone==0 else 27 if zone==1 else 18)
    # Alternating slopes of thread catch the light; preserve low-frequency colour at item scale.
    cx=(u%1)-.5
    k=(v-.90*abs(cx))%1
    thread=(.72*np.cos(tau*k)+.20*np.cos(tau*k*2))*(.62+.38*np.cos(pi*cx)**2)
    yarn=np.cos(tau*u)
    heather=(4*np.sin(tau*(1.1*x+1.5*y)) + 2.4*np.sin(tau*(3.3*x-1.6*y))+
        2*np.sin(tau*(7.5*x+8.7*y)) + rng.normal(0,3.8,(n,n)))
    coarse=np.abs((np.floor(u)%8)-4)
    if zone==0:
        rgb=np.array([104,110,81.])
        row=np.floor(v)
        band=np.abs((row-33)) # faded old oat chevrons, not embroidery piled above the knit
        fair=((row==28)|(row==37))*.34+(((band==coarse-1)&(row>=29)&(row<=36))|((row==34)&(coarse==0)))*.80
        col=rgb+fair[:,:,None]*[53,41,38]+(thread*7+yarn*3+heather)[:,:,None]
    elif zone==1:
        col=np.array([102,108,79])+ (thread*7+yarn*3+heather)[:,:,None]
    elif zone==2:
        col=np.array([109,106,82])+(10*np.cos(tau*u)+thread*3+heather)[:,:,None]
    else:
        col=np.array([135,98,78])+(np.cos(u*pi)*5+np.cos(v*1.6)*6+heather)[:,:,None]
    i,j=zone%2,zone//2;atlas[j*n:(j+1)*n,i*n:(i+1)*n]=np.clip(col,0,255)
    # A quiet tangent-space normal follows the slant of the knitted loops. Keep
    # amplitude low: the silhouette and folded geometry carry at gameplay size.
    strand=thread*.80+yarn*(.30 if zone!=2 else .75)
    gy,gx=np.gradient(strand);normal=np.dstack((-gx*.36,-gy*.36,np.ones_like(gx)))
    normal/=np.linalg.norm(normal,axis=2,keepdims=True)
    normals[j*n:(j+1)*n,i*n:(i+1)*n]=(normal*.5+.5)*255
png(OUT/'Wool.png',atlas)
png(OUT/'Yarn_Normal.png',normals)
im=bpy.data.images.load(str(OUT/'Wool.png'))
mat=bpy.data.materials.new('FP_Sweater_Wool');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');p.inputs['Roughness'].default_value=.92
p.inputs['Sheen Weight'].default_value=.19
node=mat.node_tree.nodes.new('ShaderNodeTexImage');node.image=im
mat.node_tree.links.new(node.outputs['Color'],p.inputs['Base Color'])
yarn=mat.node_tree.nodes.new('ShaderNodeTexImage');yarn.image=bpy.data.images.load(str(OUT/'Yarn_Normal.png'))
yarn.image.colorspace_settings.name='Non-Color'
norm=mat.node_tree.nodes.new('ShaderNodeNormalMap');norm.inputs['Strength'].default_value=.65
mat.node_tree.links.new(yarn.outputs['Color'],norm.inputs['Color']);mat.node_tree.links.new(norm.outputs['Normal'],p.inputs['Normal'])
def uv(zone,u,v):
    # one texel of guard space; continuous UVs at mapped seams
    return ((zone%2+.008+.984*max(0,min(1,u)))*.5,(zone//2+.008+.984*max(0,min(1,v)))*.5)
allob=[]
def make(name,verts,faces,uvs):
    mesh=bpy.data.meshes.new(name); mesh.from_pydata(verts,[],faces);mesh.update()
    lay=mesh.uv_layers.new(name='Sewn pieces')
    for f in mesh.polygons:
        f.use_smooth=True
        # Each polygon must stay inside one atlas area even where the sleeve turns
        # into its ribbed cuff; otherwise interpolated UVs cross the darn swatch.
        coords=[uvs[mesh.loops[li].vertex_index] for li in f.loop_indices]
        regions=[(int(u*2),int(v*2)) for u,v in coords]
        region=max(regions,key=regions.count)
        for li,(u,v),(ru,rv) in zip(f.loop_indices,coords,regions):
            lay.data[li].uv=(u+.5*(region[0]-ru),v+.5*(region[1]-rv))
    # Orient outward even on rolled openings and folded hems.
    bm=bmesh.new();bm.from_mesh(mesh)
    bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.000001)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]);bm.normal_update()
    # Open sewn surface: Blender renders both sides, Unity Lit culls the back.
    # The inner neck backing and darn must face the outside (positive garment Z).
    if name in ('Inside back neck', 'Hand darned elbow') and sum(f.normal.z*f.calc_area() for f in bm.faces)<0:
        bmesh.ops.reverse_faces(bm,faces=bm.faces[:])
    bm.to_mesh(mesh);bm.free()
    mesh.materials.append(mat);ob=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(ob);allob.append(ob);return ob
def cat(points,t,closed=False):
    end=len(points)-1
    t=t%len(points) if closed else max(0,min(t,end-1e-8));j=int(t);k=t-j
    def p(i):return Vector(points[i%len(points) if closed else max(0,min(end,i))])
    a,b,c,d=[p(j+i) for i in [-1,0,1,2]]
    return ((2*b)+(-a+c)*k+(2*a-5*b+4*c-d)*k*k+(-a+3*b-3*c+d)*k*k*k)*.5
def ringmesh(name,rings,uvs):
    n=len(rings[0]);f=[(j*n+i,j*n+i+1,(j+1)*n+i+1,(j+1)*n+i) for j in range(len(rings)-1) for i in range(n-1)]
    return make(name,[p for q in rings for p in q],f,[p for q in uvs for p in q])
def folds(x,y):
    # Broad cloth valleys with real relief, not painted lines.
    def groove(x0,k,s,amp):
        return amp*exp(-((x-x0-k*y)/s)**2)
    return (.037+.009*cos(12*y+6*x)+.004*sin(34*y-9*x)+groove(-.124,.16,.031,.032)
        +groove(.11,-.22,.037,.019)-groove(-.084,.07,.019,.019)
        +.026*exp(-((x-.03)/.08)**2-((y+.175)/.065)**2)
        -.010*exp(-((y+.153-.65*x+.12*x*x)/.019)**2-((x-.07)/.14)**2)
        +.013*exp(-((y+.143-.65*x+.12*x*x)/.016)**2-((x-.07)/.14)**2)
        -.009*exp(-((y+.080+.65*x)/.013)**2-((x+.08)/.12)**2))
# Closed topological ring: crown and back share rounded perimeter; real hollow neck returns
# through the collar to the back panel. Garment viewed slanted towards the high camera.
outline=[(.191,.20),(.218,.157),(.213,.079),(.197,-.001),(.194,-.085),(.200,-.152),(.184,-.213),
    (.129,-.229),(.045,-.225),(-.029,-.236),(-.115,-.226),(-.171,-.209),(-.184,-.143),
    (-.181,-.039),(-.198,.038),(-.218,.111),(-.218,.166),(-.181,.204),(-.104,.219),(-.023,.211),(.081,.221),(.154,.217)]
N=60
outline=[cat(outline,i*len(outline)/N,True) for i in range(N)]
cx,cy=-.012,.131
def radii(i):
    xo,yo=outline[i%N];a=atan2((yo-cy)/.063,(xo-cx)/.092)
    return xo,yo,a,cx+.090*cos(a),cy+.056*sin(a)
def xy(i,t):
    xo,yo,a,xi,yi=radii(i);return xi+t*(xo-xi),yi+t*(yo-yi)
def bodyuv(x,y):return uv(0,(x+.235)/.47,(y+.246)/.485)
rings=[];uvs=[]
for t,zoff,rad,side in ([(i/11,0,0,1) for i in range(12)]+[(1,-.011,.005,1),(1,-.026,.006,1),(1,-.043,.003,1)]
        +[(i/6,0,0,-1) for i in range(6,-1,-1)]+[(0,-.045,0,1),(0,-.020,0,1),(0,0,0,1)]):
    row=[];tex=[]
    for i in range(N+1):
        x,y=xy(i,t);xo,yo,a,_,_=radii(i);l=math.hypot(xo,yo) or 1
        x+=rad*xo/l;y+=rad*yo/l
        z=folds(x,y)*(1-.24*t*t)+zoff if side==1 else -.032-.010*(1-t*t)+.007*sin(x*39+y*13)
        row.append((x,y,z));tex.append(bodyuv(x,y) if side==1 else uv(1,(x+.23)/.46,(y+.245)/.48))
    rings.append(row);uvs.append(tex)
ringmesh('Body • tired wool folds',rings,uvs)
# Soft, raised oval rib-knit neck with subtle scalloping around edge.
rings=[];uvs=[];NN=64;M=8
for i in range(NN+1):
    a=tau*i/NN;r=[];tex=[]
    for j in range(M+1):
        b=tau*j/M
        scallop=.00135*cos(30*a)
        x=cx+(.091+(.013+scallop)*cos(b))*cos(a)
        y=cy+(.055+(.015+scallop)*cos(b))*sin(a)
        z=folds(x,y)+.006+.0115*sin(b)+.003*cos(a*3+1)
        r.append((x,y,z));tex.append(uv(2,i/NN,j/M))
    rings.append(r);uvs.append(tex)
ringmesh('Stretched ribbed neck',rings,uvs)
# Inside back panel of the garment curves below the crew neck. Leave real cavity depth behind the trim.
rr=[];ut=[]
for k in range(5):
    t=(.002+.998*k/4);r=[];u=[]
    for j in range(33):
        a=tau*j/32;x=cx+.101*t*cos(a);y=cy+.064*t*sin(a)
        z=-.010-.028*(1-t*t)+.007*t*sin(2*a+.5)
        r.append((x,y,z));u.append(uv(1,(x+.23)/.46,(y+.25)/.50))
    rr.append(r);ut.append(u)
ringmesh('Inside back neck',rr,ut)

def sleeve(label,pts,hand):
    n=28;nr=18; result=[];uts=[];frames=[]
    def sec(t,scale):
        c=cat(pts,(len(pts)-1)*t)
        d=cat(pts,(len(pts)-1)*min(1,t+.002))-cat(pts,(len(pts)-1)*max(0,t-.002))
        d.normalize(); across=Vector((-d.y,d.x,0)).normalized(); normal=d.cross(across).normalized()
        w=(.071-.023*t+.009*exp(-((t-.49)/.19)**2))*scale
        h=(.032-.004*t+.008*exp(-((t-.52)/.13)**2))*scale
        # Start inside the shoulder; real sewn-in cap, not an open cut tube.
        taper=.20+.80*min(1,t/.125)**.69
        return c,across,normal,w*taper,h*taper
    def put(t,scale,shift,reverse=False):
        c,h,v,w,d=sec(t,scale)
        if shift:c=c+shift*(v.cross(h))
        rr=[];tx=[]
        for j in range(nr+1):
            a=tau*j/nr
            ripple=(1+.070*sin(3*a+9*t)+.043*sin(7*a-4*t)+.065*cos(tau*(t*3.4)+cos(a)*1.8)
                +.075*exp(-((t-.36-cos(a+1)*.056)/.032)**2)-.078*exp(-((t-.40-cos(a+1)*.056)/.024)**2))
            cuff=t>.79
            if cuff:ripple+=.042*cos(12*a)-.040+.050*exp(-((1-t)/.032)**2)
            # Small bunching creases settle toward the elbow without a uniform accordion profile.
            g=.007*exp(-((t-.60-.043*cos(a))/.043)**2)-.005*exp(-((t-.68-.035*cos(a))/.034)**2)
            rr.append(c+h*cos(a)*(w*ripple+g)+v*sin(a)*(d*ripple+g*.6))
            tx.append(uv(2,j/nr,(t-.79)/.21) if cuff else uv(1,j/nr,t/.79))
        result.append(rr);uts.append(tx)
    for k in range(n+1):put(k/n,1,0)
    # Cuff rolls inward and returns to a real smaller open bore.
    put(1,.80,-.001);put(1,.65,.005);put(.97,.64,0);put(.82,.48,0);put(.80,.02,0)
    ringmesh(label,result,uts)
    return sec
left=sleeve('Left sleeve • folded inward',[(-.121,.158,-.005),(-.204,.131,0),(-.240,.055,.003),(-.240,-.013,.018),
    (-.201,-.063,.055),(-.120,-.095,.079),(-.047,-.103,.086),(.012,-.091,.090)],-1)
right=sleeve('Right sleeve • high elbow',[(.133,.170,-.002),(.199,.143,.001),(.244,.105,.007),(.250,.046,.023),
    (.205,.009,.057),(.146,-.013,.082),(.084,-.014,.091),(.042,-.002,.097)],1)
# A single subtle rust-coloured darning is integrated directly onto the right elbow.
rr=[];ut=[]
for k in range(9):
    t=.46+.14*k/8;c,h,v,w,d=right(t,1)
    r=[];u=[]
    for j in range(9):
        x=(j/8-.5)*1.35*(.32+.68*(abs(sin(pi*k/8))**.45))
        a=pi*.50+x
        ripple=(1+.070*sin(3*a+9*t)+.043*sin(7*a-4*t)+.065*cos(tau*(t*3.4)+cos(a)*1.8)
                +.075*exp(-((t-.36-cos(a+1)*.056)/.032)**2)-.078*exp(-((t-.40-cos(a+1)*.056)/.024)**2))
        g=.007*exp(-((t-.60-.043*cos(a))/.043)**2)-.005*exp(-((t-.68-.035*cos(a))/.034)**2)
        r.append(c+h*cos(a)*(w*ripple+g)+v*sin(a)*(d*ripple+g*.6+.0018))
        u.append(uv(3,j/8,k/8))
    rr.append(r);ut.append(u)
ringmesh('Hand darned elbow',rr,ut)
# Soft tapered waistband, wide enough to tuck into the folded sides; face is rib knit.
rr=[];ut=[]
for i in range(36):
    t=i/35;x=-.182+.372*t;y=-.201-.012*sin(pi*t)-.003*sin(4*pi*t+1)
    w=(.14+.86*max(0,sin(pi*t))**.35);r=[];u=[]
    for j in range(11):
        a=tau*j/10;yy=y+.022*cos(a)*w
        z=folds(x,yy)*.73+.001+.015*sin(a)*w+.0025*sin(5*t+1)
        r.append((x,yy,z));u.append(uv(2,t,j/10))
    rr.append(r);ut.append(u)
ringmesh('Turned up hem',rr,ut)
# Bake meshes in place. Body slants rearward; face remains readable from above and front.
bpy.ops.object.select_all(action='DESELECT')
for ob in allob:ob.select_set(True)
bpy.context.view_layer.objects.active=allob[0]
bpy.ops.object.join();obj=bpy.context.object;obj.name='Mothers_Sweater';obj.data.name='SewnWool'
obj.data.transform(Matrix.Scale(.942,4) @ Matrix.Translation((0,0,-.046)) @ Matrix.Rotation(math.radians(21),4,'X') @ Matrix.Rotation(math.radians(-6),4,'Z'))
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',
   apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',use_mesh_modifiers=True,bake_anim=False,path_mode='STRIP',add_leaf_bones=False)
obj.data.calc_loop_triangles();print('Triangles:',len(obj.data.loop_triangles),'dimensions:',obj.dimensions[:])
