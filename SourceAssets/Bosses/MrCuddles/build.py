"""Original Mr. Cuddles; Blender 4.3+, source, export and two review renders."""
from pathlib import Path
import math
from math import sin, cos, pi, tau
from itertools import pairwise
import random
import sys
import bpy
import numpy as np
from mathutils import Vector

root=Path.cwd()
assets=root/"Assets/_Game/Art/Bosses/MrCuddles"
source=root/"SourceAssets/Bosses/MrCuddles"
args=sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
fbx_only="--fbx-only" in args
review=next((Path(arg) for arg in args if arg!="--fbx-only"),source)
review.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.name="MR CUDDLES | Look development"
rng=random.Random(8261)
# A single padded atlas and two meshes, with painted game-scale material contrast.
colors=[(.42,.31,.215),(.31,.215,.149),(.265,.175,.128),(.52,.38,.244),
        (.57,.443,.285),(.667,.558,.386),(.16,.111,.091),(.343,.115,.110),
        (.535,.248,.18),(.741,.656,.468),(.65,.502,.338),(.093,.069,.056),
        (.105,.101,.103),(.346,.29,.238),(.52,.31,.241),(.35,.273,.197)]
FUR, SIDES, WORN, PATCH, BELLY, SNOUT, HOLE, RED, SEAM, THREAD, LINT, MOUTH, BUTTON, RIM, RAW, BACK = range(16)
img=bpy.data.images.new("Cuddles_Textile",512,512,alpha=False)
pix=np.ones((512,512,4),dtype=np.float32)
prng=np.random.default_rng(1284)
jj,ii=np.meshgrid(np.arange(128),np.arange(128),indexing="ij")
for i,col in enumerate(colors):
    u,v=i%4*128,i//4*128
    fibers=sin(i*4.12)*.015 + .045*np.sin(ii*pi/2)*np.cos(jj*pi/2)+prng.normal(0,.026,(128,128))
    fibers+=.025*np.sin(1.33*ii + .079*jj + i*.79)+.021*np.cos(.17*ii+.064*jj)
    fibers+=.09*(prng.random((128,128))>.988)-.092*(prng.random((128,128))>.976)
    if i in (BUTTON,HOLE,MOUTH):fibers*=.36
    pix[v:v+128,u:u+128,:3]=np.clip(np.asarray(col)[None,None,:]+fibers[:,:,None],.007,.95)
img.pixels.foreach_set(pix.reshape(-1))
img.filepath_raw=str(assets/"Cuddles_Textile.png");img.file_format="PNG";img.save();img.pack()
mat=bpy.data.materials.new("Cuddles_Textile");mat.use_nodes=True
p=mat.node_tree.nodes.get("Principled BSDF")
p.inputs["Roughness"].default_value=.88
tex=mat.node_tree.nodes.new("ShaderNodeTexImage");tex.image=img
mat.node_tree.links.new(tex.outputs["Color"],p.inputs["Base Color"])

bone_specs=[
 ("Root",(0,0,0),(0,0,.24),None),("Pelvis",(0,.05,.79),(.03,.055,1.08),"Root"),
 ("Chest",(.03,.055,1.08),(.092,.06,1.68),"Pelvis"),("Head",(.092,.06,1.68),(.18,.01,2.18),"Chest"),
 ("Ear_L",(.403,.026,2.192),(.57,.02,2.41),"Head"),("Ear_R",(-.263,.03,2.07),(-.415,-.04,2.18),"Head"),
 ("Thigh_L",(.285,.024,.826),(.364,-.027,.399),"Pelvis"),("Shin_L",(.364,-.027,.399),(.376,-.092,.157),"Thigh_L"),
 ("Foot_L",(.376,-.092,.157),(.415,-.42,.09),"Shin_L"),("Thigh_R",(-.258,.085,.815),(-.393,.017,.444),"Pelvis"),
 ("Shin_R",(-.393,.017,.444),(-.388,-.038,.171),"Thigh_R"),("Foot_R",(-.388,-.038,.171),(-.416,-.386,.095),"Shin_R"),
 ("UpperArm_L",(.55,.008,1.62),(.83,-.025,1.18),"Chest"),("Forearm_L",(.83,-.025,1.18),(.995,-.091,.75),"UpperArm_L"),
 ("Hand_L",(.995,-.091,.75),(1.05,-.21,.46),"Forearm_L"),("UpperArm_R",(-.55,.059,1.535),(-.855,-.045,1.061),"Chest"),
 ("Forearm_R",(-.855,-.045,1.061),(-.997,-.185,.63),"UpperArm_R"),
 ("Hand_R",(-.997,-.185,.63),(-1.07,-.32,.37),"Forearm_R"),
 ]
rigdata=bpy.data.armatures.new("Cuddles • bones")
rig=bpy.data.objects.new("Cuddles_Rig",rigdata)
sc.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig;rig.select_set(True);rig.show_in_front=True
bpy.ops.object.mode_set(mode="EDIT")
for n,h,t,par in bone_specs:
    b=rigdata.edit_bones.new(n);b.head=h;b.tail=t
    if par:b.parent=rigdata.edit_bones[par]
bpy.ops.object.mode_set(mode="OBJECT")

class Mesh:
    def __init__(self):
        self.v=[];self.f=[];self.weights=[];self.shades=[];self.uvs=[]
    def point(self,p,w):
        self.v.append(tuple(p))
        self.weights.append({w:1.} if isinstance(w,str) else w)
        return len(self.v)-1
    def face(self,ids,k,uv=None):
        self.f.append(tuple(ids));self.shades.append(k)
        if uv is None:
            off=rng.random()*.22
            uv=[(off+.34*(1+cos(i*tau/len(ids)))*.5,off+.51*(1+sin(i*tau/len(ids)))*.5) for i in range(len(ids))]
        self.uvs.append(uv)
    def orbit(self,levels,n,w,mat,rotate=0,rough=.016):
        ids=[];points=[]
        seed=rng.random()*tau
        for row,(cx,cy,z,rx,ry) in enumerate(levels):
            ring=[]
            for j in range(n):
                a=j*tau/n+rotate
                q=1+rough*(sin(a*3+seed)*.52+sin(a*7+row*.43)*.35)
                ring.append(Vector((cx+rx*q*cos(a),cy+ry*q*sin(a),z+rough*.25*sin(a*3+row))))
            points.append(ring)
            ids.append([self.point(p,w(row) if callable(w) else w) for p in ring])
        self.face(tuple(reversed(ids[0])), mat if isinstance(mat,int) else mat(0,0))
        for i,(l,r) in enumerate(pairwise(ids)):
            for j in range(n):
                k=(j+1)%n
                shade=mat if isinstance(mat,int) else mat(i,j)
                self.face((l[j],l[k],r[k],r[j]),shade,[
                    (j/n,i/(len(ids)-1)),((j+1)/n,i/(len(ids)-1)),
                    ((j+1)/n,(i+1)/(len(ids)-1)),(j/n,(i+1)/(len(ids)-1))])
        self.face(ids[-1],mat if isinstance(mat,int) else mat(len(ids)-2,0))
        return points
    def lobes(self,center,rad,w,shade,tilt=0,sections=12,lat=7):
        x,y,z=center;rx,ry,rz=rad
        levels=[]
        for i in range(lat+1):
            t=-pi/2+(pi*i/lat)
            d=max(.075,cos(t))
            levels.append((x+tilt*sin(t),y+.013*sin(t),z+rz*sin(t),rx*d,ry*d))
        return self.orbit(levels,sections,w,shade,rough=.048)
    def tube(self,path,r,w,shade,n=5):
        rings=[]
        for i,p in enumerate(path):
            q=Vector(p)
            t=(Vector(path[min(i+1,len(path)-1)])-Vector(path[max(0,i-1)])).normalized()
            a=t.cross(Vector((0,1,0) if abs(t.y)<.8 else (0,0,1))).normalized()
            b=t.cross(a).normalized()
            radius=r(i/len(path)) if callable(r) else r
            rings.append([self.point(q+radius*(a*cos(j*tau/n)+b*sin(j*tau/n)),w) for j in range(n)])
        for u,v in pairwise(rings):
            for j in range(n):k=(j+1)%n;self.face((u[j],u[k],v[k],v[j]),shade)
        self.face(tuple(reversed(rings[0])),shade);self.face(rings[-1],shade)
    def disc(self,p,radii,depths,w,shades,skew=0,n=14):
        # Elliptical recessed face feature, rings normal to front (-Y), no translucent decals.
        x,y,z=p;rx,rz=radii
        rings=[]
        for d,sc in depths:
            rings.append([self.point((x+rx*sc*cos(k*tau/n)+skew*sc*sin(k*tau/n),y-d,z+rz*sc*sin(k*tau/n)),w)
                          for k in range(n)])
        for i,(a,b) in enumerate(pairwise(rings)):
            for j in range(n):
                k=(j+1)%n
                self.face((a[j],a[k],b[k],b[j]),shades[i])
        self.face(rings[-1],shades[-1])
    def surface_rim(self,path,width,w,shade):
        # A flush jagged strip using actual depth variation.
        a=[];b=[]
        for i,(x,y,z) in enumerate(path):
            a.append(self.point((x,y,z+width*(.72+.35*sin(i*2.7))),w))
            b.append(self.point((x,y-.003,z-width*(.70+.29*cos(i*2.1))),w))
        for j in range(len(a)-1):self.face((b[j],b[j+1],a[j+1],a[j]),shade)
    def finish(self,n):
        data=bpy.data.meshes.new(n)
        data.from_pydata(self.v,[],self.f)
        data.update()
        uv=data.uv_layers.new(name="TextileAtlas")
        for poly,shade,tile in zip(data.polygons,self.shades,self.uvs):
            x,y=shade%4*.25,shade//4*.25
            for loop,(u,v) in zip(poly.loop_indices,tile):
                uv.data[loop].uv=(x+.012+.226*u,y+.012+.226*v)
            poly.use_smooth=False
        ob=bpy.data.objects.new(n,data);sc.collection.objects.link(ob)
        ob.parent=rig;data.materials.append(mat)
        groups={b.name:ob.vertex_groups.new(name=b.name) for b in rigdata.bones}
        for i,ws in enumerate(self.weights):
            for name,w in ws.items():groups[name].add([i],w,"REPLACE")
        arm=ob.modifiers.new("Plush articulation","ARMATURE");arm.object=rig
        return ob

body=Mesh();detail=Mesh()
def panel(i,j):
    if i in (0,1):return SIDES
    if j in range(10,18) and i in (2,3,4,5):return FUR
    if j in (0,1,2,6,7,8):return SIDES
    return FUR if (j+i)%7 else BACK
def torso_weight(row):
    t=min(1.,max(0.,(row-1)/5))
    return {"Pelvis":1-t,"Chest":t}
body.orbit([(.025,.036,.65,.245,.21),(.007,.036,.73,.39,.295),
            (-.013,.061,.874,.531,.340),(-.015,.075,1.060,.592,.392),
            (.008,.086,1.226,.62,.400),(.049,.082,1.43,.625,.375),
            (.071,.08,1.628,.522,.30),(.082,.057,1.795,.308,.205),
            (.101,.048,1.852,.195,.162)], 20, torso_weight,panel,rough=.023)
body.lobes((-.062,-.263,1.146),(.435,.21,.417),{"Pelvis":.37,"Chest":.63},
           lambda i,j:BELLY if (i+j)%9 else PATCH,tilt=.105,sections=18,lat=9)
body.lobes((.313,.325,1.342),(.23,.18,.255),"Chest",PATCH,tilt=-.030,sections=12,lat=7)
body.lobes((-.438,.249,1.16),(.235,.191,.349),"Chest",SIDES,tilt=.016,sections=12,lat=7)
body.lobes((.024,.343,.865),(.139,.171,.144),"Pelvis",WORN,sections=10,lat=6)
# Asymmetric fabric head and old split ears.
body.orbit([(.076,-.008,1.659,.206,.206),(.102,-.007,1.742,.34,.273),
 (.102,-.018,1.861,.423,.321),(.110,-.003,2.010,.421,.328),
 (.127,.015,2.131,.393,.292),(.164,.036,2.242,.326,.24),
 (.183,.042,2.313,.193,.162),(.178,.033,2.334,.068,.074)],20,"Head",
 lambda i,j:SIDES if i<2 or j in (1,2,3,4) else FUR,rough=.035)
body.lobes((.458,.012,2.235),(.198,.128,.213),"Ear_L",FUR,tilt=.114,sections=11,lat=7)
body.lobes((.532,-.087,2.278),(.109,.041,.134),"Ear_L",PATCH,tilt=.048,sections=10,lat=6)
body.lobes((-.278,-.016,2.067),(.16,.126,.159),"Ear_R",SIDES,tilt=-.100,sections=10,lat=7)
body.lobes((-.338,-.105,2.08),(.079,.036,.096),"Ear_R",RAW,tilt=-.042,sections=9,lat=6)
# Squashed snout broad enough to read from top-down, with patchy double cheeks.
body.lobes((.077,-.324,1.858),(.284,.208,.184),"Head",SNOUT,tilt=.073,sections=16,lat=8)
body.lobes((-.055,-.427,1.794),(.123,.078,.094),"Head",PATCH,tilt=.032,sections=10,lat=6)
body.lobes((.150,-.436,1.775),(.120,.082,.093),"Head",SNOUT,tilt=.034,sections=10,lat=6)
# Angled nose and stitch repairs; eye on viewer's right is an intact, lashed button.
body.lobes((.094,-.499,1.899),(.1,.055,.062),"Head",HOLE,tilt=-.020,sections=10,lat=5)
detail.disc((.302,-.268,2.025),(.132,.130),[(0,1),(.029,.96),(.042,.76),(.048,.64)],
            "Head",[SEAM,RIM,BUTTON,BUTTON],skew=-.031,n=16)
detail.disc((.294,-.321,2.019),(.086,.082),[(0,1),(.011,.84),(.012,.69)],
            "Head",[RIM,BUTTON,BUTTON],skew=-.009,n=14)
for x,z in [( .276,2.040),(.319,2.041),(.278,1.995),(.312,1.997)]:
    detail.disc((x,-.336,z),(.0095,.009),[(0,1),(.002,.63)],"Head",[HOLE,HOLE],n=7)
detail.tube([(.273,-.349,2.040),(.293,-.356,2.023),(.315,-.350,1.997)],.0066,"Head",THREAD,6)
detail.tube([(.317,-.350,2.043),(.299,-.357,2.022),(.276,-.350,1.997)],.0053,"Head",THREAD,6)
# Missing button socket is a genuine stepped inset and ring of torn edges, not a second black button.
detail.disc((-.108,-.265,1.997),(.122,.114),[(0,1),(.035,.95),(.051,.75),(.045,.65),(.025,.35)],
            "Head",[SIDES,SEAM,RAW,HOLE,MOUTH],skew=.018,n=16)
for j in range(12):
    a=j*tau/12
    x=-.108+.102*cos(a);z=1.997+.103*sin(a)
    detail.tube([(x,-.312,z),(x+.012*cos(a+.2),-.328,z+.009*sin(a)),(x+.027*cos(a),-.320,z+.024*sin(a))],
                .0024,"Head",THREAD,5)
# Mouth seam open at the left, its interrupted stitches let the rag doll look angry, not comic.
mouth=[(-.129,-.445,1.822),(-.095,-.491,1.807),(-.038,-.515,1.780),
       (.014,-.525,1.766),(.072,-.529,1.766),(.122,-.525,1.775),
       (.179,-.515,1.789),(.23,-.472,1.813)]
detail.surface_rim(mouth,.024,"Head",MOUTH)
detail.tube(mouth,.008,"Head",HOLE,5)
detail.tube([(.096,-.552,1.892),(.075,-.535,1.831),(.072,-.529,1.776)],.0062,"Head",HOLE,5)
for k,(x,y,z) in enumerate(mouth[::2]):
    if k==1:continue
    for sign in (-1,1):
        detail.tube([(x-.009,y-.003,z-.014*sign),(x,y-.012,z),(x+.009,y-.003,z+.014*sign)],
                    .0027,"Head",THREAD,5)
# Distinct shoulder-to-paw silhouettes. Body skin blends through the elbow seam;
# fingers and claws remain fabric protrusions rather than metallic talons.
for side,key in ((1,"L"),(-1,"R")):
    ma=1.0 if side>0 else 1.12
    a,b,c="UpperArm_"+key,"Forearm_"+key,"Hand_"+key
    z=.00 if side>0 else -.10
    y=.0 if side>0 else -.105
    armlevels=[(side*1.014,y-.102,.645+z,.147*ma,.138*ma),
               (side*1.007,y-.099,.738+z,.197*ma,.176*ma),
               (side*.940,y-.085,.906+z,.209*ma,.198*ma),
               (side*.868,y-.045,1.083+z,.231*ma,.203*ma),
               (side*.807,y+.0,1.221+z,.233*ma,.209*ma),
               (side*.705,y+.022,1.421+z,.271*ma,.229*ma),
               (side*.592,y+.026,1.601+z,.264*ma,.242*ma),
               (side*.555,y+.037,1.748+z,.193*ma,.168*ma),
               (side*.535,y+.032,1.797+z,.094*ma,.112*ma)]
    armw=lambda i:{a:0 if i<=2 else (.32 if i==3 else .78 if i==4 else 1),
                   b:1 if i<=2 else (.68 if i==3 else .22 if i==4 else 0)}
    body.orbit(armlevels,14,armw,lambda i,j:(WORN if i<2 or j in (0,1,7,8) else PATCH if side<0 and i in (3,4) and j in range(8,12) else FUR),rough=.03)
    body.lobes((side*1.015,y-.151,.607+z),(.227*ma,.224*ma,.235*ma),{b:.23,c:.77},
           lambda i,j:SIDES if i<4 else FUR,tilt=side*.035,sections=13,lat=7)
    body.lobes((side*.881,y-.178,.563+z),(.097,.115,.127),c,PATCH,tilt=-side*.020,sections=10,lat=6)
    body.lobes((side*1.011,y-.319,.522+z),(.145,.044,.127),c,WORN,tilt=side*.025,sections=11,lat=6)
    for k in range(3):
        q=side*(.941+.081*k)
        body.lobes((q,y-.252,.406+z +(.011*k)),(.057,.097,.097),c,SIDES,tilt=-side*.024,sections=9,lat=6)
        detail.tube([(q-.013,y-.340,.465+z),(q,y-.353,.447+z),(q+.011,y-.339,.433+z)],.0037,c,SEAM,5)
    body.lobes((side*.325,.028,.599 if side>0 else .637),(.245,.251,.316),
           "Thigh_"+key,lambda i,j:SIDES if i<4 else FUR,tilt=-side*.068,sections=12,lat=8)
    body.lobes((side*.371,-.012,.338 if side>0 else .395),(.201,.194,.239),
           {"Thigh_"+key:.20,"Shin_"+key:.80},WORN,tilt=-side*.015,sections=11,lat=7)
    body.orbit([(side*.389,-.223,.028,.166,.228),(side*.391,-.230,.058,.222,.266),
           (side*.385,-.204,.146,.225,.244),(side*.382,-.163,.257,.152,.172),
           (side*.382,-.101,.290,.109,.114)],13,"Foot_"+key,
           lambda i,j:HOLE if i==0 else WORN if i==1 else PATCH if j in range(6,11) else FUR,rough=.024)
    detail.disc((side*.393,-.443,.136),(.131,.072),[(0,1),(.009,.96),(.017,.79)],"Foot_"+key,[RIM,BACK,BACK],skew=-side*.012,n=13)
    for k in (-1,0,1):
        q=side*.393+k*.067
        detail.tube([(q-.007,-.502,.126),(q,-.507,.105),(q+.012,-.482,.071)],.0046,"Foot_"+key,THREAD,5)

# Rayfit repairs on the real surface. Front points are fit only to the same host as
# the textile patch, and vertices share its bone weights.
from mathutils.bvhtree import BVHTree
bvh=BVHTree.FromPolygons(body.v,body.f,all_triangles=False)
def fit_front(x,z,offset=.007,back=False):
    sign=1 if back else -1
    h,*_=bvh.ray_cast(Vector((x,sign*2,z)),Vector((0,-sign,0)))
    if h is None:return (x,sign*.339,z)
    return (h.x,h.y+sign*offset,h.z)
def frontline(xzs,width,shade,bone,offset=.008,back=False):
    xyz=[fit_front(x,z,offset,back) for x,z in xzs]
    detail.surface_rim(xyz,width,bone,shade)
    return xyz
def cross(x,z,dx,dz,bone,back=False,slack=.008):
    for sign in (-1,1):
        start=fit_front(x-dx,z-dz*sign,.011,back)
        end=fit_front(x+dx,z+dz*sign,.012,back)
        mid=fit_front(x,z,.016+slack,back)
        detail.tube([start,mid,end],.0037 if dz>.014 else .0027,bone,THREAD,5)

# Belly ripped open diagonally. Off-white knots and lint protrude through a dark slash.
ripped=[(-.275,1.327),(-.232,1.278),(-.184,1.256),(-.110,1.218),(-.053,1.157),
        (-.028,1.117),(.029,1.105),(.081,1.054),(.125,1.005),(.169,.971)]
bellyw={"Pelvis":.37,"Chest":.63}
frontline(ripped,.041,SEAM,bellyw,offset=.015)
frontline(ripped,.025,MOUTH,bellyw,offset=.023)
for k,(x,z) in enumerate(ripped):
    if k in (3,4,5,6):
        xx,yy,zz=fit_front(x,z,.036)
        for j in range(3):
            tx=xx+rng.uniform(-.031,.033)
            ty=yy-rng.uniform(.012,.035)
            tz=zz+rng.uniform(-.024,.018)
            detail.lobes((tx,ty,tz),(rng.uniform(.021,.036),.025,rng.uniform(.020,.035)),bellyw,LINT if j<2 else SNOUT,
                         tilt=.010,sections=7,lat=4)
        continue
    cross(x,z,.018,.021,bellyw)
back_path=[(-.23,1.46),(-.29,1.404),(-.312,1.31),(-.306,1.26),(-.259,1.18),(-.185,1.12)]
frontline(back_path,.018,WORN,"Chest",back=True)
for x,z in back_path:cross(x,z,.019,.013,"Chest",back=True)
head_line=[(.251,2.273),(.218,2.238),(.184,2.196),(.169,2.161),(.133,2.114),(.103,2.063)]
frontline(head_line,.011,RAW,"Head")
for x,z in head_line[1:]:cross(x,z,.013,.012,"Head",slack=.002)
arm_line=[(-.740,1.405),(-.782,1.367),(-.817,1.318),(-.868,1.294)]
frontline(arm_line,.015,SEAM,"UpperArm_R")
for x,z in arm_line:cross(x,z,.014,.017,"UpperArm_R",slack=.005)
# Ripped ear edge with tangled inner filling and old, desaturated red repair tag.
for j in range(11):
    pos=(-.408+rng.uniform(-.055,.035),-.067+rng.uniform(-.03,.026),2.167+rng.uniform(-.021,.050))
    detail.lobes(pos,(.025,.023,.023),"Ear_R",LINT,tilt=-.013,sections=7,lat=3)
    if j%2==0:
        q=Vector(pos)
        detail.tube([q,q+Vector((-.024,-.011,.010)),q+Vector((-.043,-.004,.003))],.0023,"Ear_R",THREAD,4)
detail.disc((.278,-.287,1.480),(.093,.069),[(0,1),(.007,.94),(.015,.87)],
            "Chest",[WORN,RED,RED],skew=.022,n=8)
for x,z in [(.236,1.479),(.271,1.459),(.304,1.465),(.334,1.484)]:
    detail.tube([(x-.009,-.313,z-.01),(x,-.319,z+.009),(x+.012,-.312,z-.005)],.004,"Chest",THREAD,5)
body_obj=body.finish("Cuddles_Plush")
detail_obj=detail.finish("Cuddles_Stitches_and_Button")

def set_pose(entries):
    for b in rig.pose.bones:
        b.rotation_mode="XYZ";b.rotation_euler=(0,0,0);b.location=(0,0,0)
    for name,degrees in entries.items():
        b=rig.pose.bones[name]
        # Apply in model axes: X pitch, Y roll, Z yaw, independent of bone roll.
        from mathutils import Euler
        target=Euler(tuple(math.radians(v) for v in degrees),"XYZ").to_matrix()
        r=b.bone.matrix_local.to_3x3()
        b.rotation_euler=(r.inverted()@target@r).to_euler("XYZ")

def key_action(name,marks):
    rig.animation_data_create()
    action=bpy.data.actions.new(name);action.use_fake_user=True
    rig.animation_data.action=action
    for frame,pose in marks:
        set_pose(pose)
        for b in rig.pose.bones:
            b.keyframe_insert(data_path="rotation_euler",frame=frame,group=b.name)
    action.use_frame_range=True;action.frame_start=marks[0][0];action.frame_end=marks[-1][0]
    return action
neutral={"Head":(0,-5,1),"Chest":(5,0,3),"UpperArm_R":(-8,0,-1),"UpperArm_L":(-2,0,3)}
gather={"Chest":(-10,6,-6),"Head":(10,4,-10),"Ear_L":(15,0,-3),
        "UpperArm_L":(-112,-10,5),"Forearm_L":(-28,0,23),"UpperArm_R":(-103,13,9),"Forearm_R":(-23,0,-17),
        "Hand_L":(-12,0,10),"Hand_R":(-17,0,-8)}
slam={"Chest":(21,-2,4),"Head":(-19,0,6),"Ear_L":(-23,0,0),"Ear_R":(-11,0,10),
      "UpperArm_L":(-20,11,0),"Forearm_L":(4,0,2),"Hand_L":(7,-5,0),
      "UpperArm_R":(-22,-7,0),"Forearm_R":(6,0,-2),"Hand_R":(11,10,0)}
recoil={"Chest":(-13,10,-10),"Head":(22,-12,14),"Ear_L":(-13,0,0),"Ear_R":(21,0,3),
        "UpperArm_L":(18,16,5),"UpperArm_R":(5,-16,-7),"Forearm_L":(-12,0,-6),"Forearm_R":(-16,1,7)}
idle=key_action("Idle",[(1,neutral),(22,{**neutral,"Chest":(7,1,4),"Head":(2,-4,-1),"Ear_R":(5,0,2)}),(43,neutral)])
wind=key_action("Windup",[(1,neutral),(10,{**neutral,"Chest":(-4,1,-2),"Head":(6,-2,-4),
                                              "UpperArm_L":(-68,-7,5),"UpperArm_R":(-63,9,5)}),(23,gather)])
attack=key_action("Slam",[(1,gather),(7,slam),(12,{**slam,"Head":(-14,1,3),"Ear_L":(7,1,3)}),(29,neutral)])
stag=key_action("Stagger",[(1,neutral),(8,recoil),(16,{**neutral,"Chest":(8,3,6),"Head":(5,-7,-3)}),(27,neutral)])
rig.animation_data.action=None
set_pose({})
sc.render.fps=30

# Export the authoritative model, then construct the review stage, so scenes never import lights/camera.
bpy.ops.object.select_all(action="DESELECT")
for o in (rig,body_obj,detail_obj):o.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(assets/"MrCuddles.fbx"),use_selection=True,
    object_types={"ARMATURE","MESH"},axis_forward="-Z",axis_up="Y",apply_unit_scale=True,
    apply_scale_options="FBX_SCALE_UNITS",add_leaf_bones=False,mesh_smooth_type="FACE",
    # Twisted stitch ribbons should import as explicit triangles, not nonplanar n-gons.
    use_triangles=True,bake_anim=True,bake_anim_use_all_bones=True,bake_anim_use_nla_strips=False,
    bake_anim_use_all_actions=True,bake_anim_simplify_factor=.03)

if fbx_only:
    sys.exit(0)

stage=bpy.data.collections.new("Review only (exclude from export)")
sc.collection.children.link(stage)
def stage_only(o):
    for collection in list(o.users_collection):collection.objects.unlink(o)
    stage.objects.link(o)
def look(o,point):
    o.rotation_euler=(Vector(point)-o.location).to_track_quat("-Z","Y").to_euler()
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,.001))
plane=bpy.context.object;plane.name="Preview floor";stage_only(plane)
floor=bpy.data.materials.new("Charcoal stage");floor.diffuse_color=(.080,.072,.077,1)
plane.data.materials.append(floor)
for xyz,w,s,color in [((2,-4.8,5.6),720,5.8,(1,.83,.62)),((-3.9,-1.7,4.0),570,4.0,(.58,.65,.90)),
                        ((1.2,3.8,4.2),930,3.9,(1,.53,.30))]:
    bpy.ops.object.light_add(type="AREA",location=xyz)
    o=bpy.context.object;o.data.energy=w;o.data.size=s;o.data.color=color;look(o,(0,0,1.12));stage_only(o)
sc.world=bpy.data.worlds.new("Old playroom haze")
sc.world.use_nodes=True
sc.world.node_tree.nodes.get("Background").inputs[0].default_value=(.092,.078,.099,1)
sc.world.node_tree.nodes.get("Background").inputs[1].default_value=.55
bpy.ops.object.camera_add(location=(3.40,-8.25,4.15));cam=bpy.context.object;stage_only(cam)
sc.camera=cam;cam.data.type="ORTHO";cam.data.ortho_scale=3.38
look(cam,(0,-.02,1.24))
sc.render.engine="BLENDER_EEVEE_NEXT";sc.eevee.taa_render_samples=24
sc.render.resolution_y=900;sc.render.resolution_x=900;sc.render.resolution_percentage=100
sc.view_settings.view_transform="AgX"
sc.view_settings.look="AgX - Medium High Contrast"
rig.animation_data.action=idle
sc.frame_set(1)
bpy.ops.object.select_all(action="DESELECT")
rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(source/"MrCuddles.blend"),compress=True)
for label,pose,frame,at,focus,zoom in [
    ("portrait",idle,1,(2.3,-8,3.15),(0,-.10,1.24),3.12),
    ("windup",wind,23,(2.1,-4.7,8.5),(0,-.12,1.37),3.7),
    ("slam",attack,8,(-2.1,-5.7,6.6),(0,-.12,1.14),3.28)]:
    rig.animation_data.action=pose;sc.frame_set(frame)
    cam.location=at;look(cam,focus);cam.data.ortho_scale=zoom
    sc.render.filepath=str(review/(label+".png"))
    bpy.ops.render.render(write_still=True)
print("CUDDLES",len(rigdata.bones),[(o.name,len(o.data.vertices),len(o.data.polygons)) for o in (body_obj,detail_obj)])
