"""Build Octaver, a longer wide floor effects controller with parallel analog signal meters. One mesh and material, no new pickup logic."""
import bpy,bmesh,math,sys
from math import sin,cos,pi
from pathlib import Path
from mathutils import Vector, Matrix
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(exist_ok=True,parents=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
vs=[];fs=[];groups=[]
def face(indices,k):fs.append(list(indices));groups.append(k)
def loft(rings,ks,caps):
    N=len(rings[0]);offset=len(vs)
    for r in rings:vs.extend(r)
    for j,k in enumerate(ks):
        for i in range(N):
            a=offset+j*N+i;b=offset+j*N+(i+1)%N
            face((a,b,b+N,a+N),k)
    if caps[0]!=None:face(reversed(range(offset,offset+N)),caps[0])
    if caps[1]!=None:face(range(offset+(len(rings)-1)*N,offset+len(rings)*N),caps[1])
def rounded(w,h,r,x=0,y=0,steps=6):
    p=[]
    for cx,cy,a in [(w/2-r,h/2-r,0),(-w/2+r,h/2-r,90),(-w/2+r,-h/2+r,180),(w/2-r,-h/2+r,270)]:
        for i in range(steps+1):
            t=math.radians(a+90*i/steps);p.append((x+cx+r*cos(t),y+cy+r*sin(t)))
    return p
def slab(spec,ks,caps,x=0,y=0,steps=6):
    rings=[]
    for w,h,r,z,slope in spec:
        rings.append([(a,b,z+(b-y)*slope) for a,b in rounded(w,h,r,x,y,steps)])
    loft(rings,ks,caps)
def revol(x,y,z,profile,ks,cap,segments=32,angle=0,axis=0,lobes=0):
    rings=[]
    for r,height,flute in profile:
        ring=[]
        for i in range(segments):
            a=angle+2*pi*i/segments;rad=r+(flute*cos(lobes*(a-angle)) if lobes else 0)
            q=(rad*cos(a),rad*sin(a),height)
            if axis: q=(axis*q[2],q[0],axis*q[1])
            ring.append((x+q[0],y+q[1],z+q[2]))
        rings.append(ring)
    loft(rings,ks,cap)
# Thin stamped-steel case, stretched horizontally: tall face and deep flat rear lid
# are deliberately not the three-knob distortion pedal or wedge-shaped Fuzz.
slab([(.567,.395,.035,-.106,0),(.583,.410,.037,-.102,0),(.584,.412,.037,-.094,0)], [2,8],(8,8))
slab([(.584,.412,.036,-.090,0),(.599,.427,.037,-.081,0),(.605,.434,.040,-.065,0),(.607,.436,.041,.016,.018),
      (.598,.429,.038,.029,.018),(.585,.418,.034,.036,.018)],[3,1,1,1,2],(3,None))
# Continuous stainless lip folds down into recessed face panel.
slab([(.585,.418,.034,.036,.018),(.577,.410,.032,.043,.018),(.548,.380,.025,.044,.018),
      (.540,.371,.024,.038,.018),(.536,.366,.022,.028,.018)], [2,2,2,3],(None,0))
# Recessed dual signal bars: each has its own dark lens surround, six separate smoked
# pressed windows at varied sizes; warm and cool quiet passive glass, no fake-lit meters.
for yy,tile in [(0.064,6),(-0.006,7)]:
    z=.028+yy*.018
    slab([(.298,.055,.009,z,.018),(.307,.065,.012,z+.003,.018),(.304,.062,.010,z+.009,.018),
          (.289,.048,.008,z+.010,.018),(.283,.044,.006,z+.004,.018)], [2,2,3,3],(None,3),x=.006,y=yy,steps=6)
    for i,hh in enumerate([.027,.023,.020,.017,.014,.010] if tile==6 else [.010,.015,.020,.024,.020,.017]):
        xx=-.103+.043*i
        z1=z+.008
        slab([(.035,hh+.004,.004,z1,.018),(.033,hh,.003,z1+.004,.018),(.030,max(.006,hh-.002),.003,z1+.006,.018)], [3,tile],(None,tile),x=xx,y=yy,steps=3)
# Separately knurled low metal-capped knobs, outboard so meter bay remains unobscured.
for x,at in [(-.218,131),(.218,38)]:
    y=.108;z=.028+y*.018
    revol(x,y,z,[(.040,0,0),(.047,.003,0),(.048,.009,0),(.044,.014,0)],[2,2,2],(None,2))
    revol(x,y,z,[(.038,.013,0),(.041,.019,.0015),(.041,.037,.0026),(.036,.041,0)], [3,3,3],(None,2),segments=52,lobes=13)
    # Radiused brushed inner cap and contrasting radial index.
    revol(x,y,z,[(.028,.041,0),(.028,.042,0),(.026,.045,0)], [2,2],(None,2),segments=32)
    an=math.radians(at)
    def ptr(c,dy):
        return [(x+cos(an)*(u+c)-sin(an)*v,y+sin(an)*(u+c)+cos(an)*v,z+.0452+dy) for u,v in [(-.012,-.002),(.012,-.002),(.012,.002),(-.012,.002)]]
    loft([ptr(.015,0),ptr(.015,.0010)],[3],(None,3))
# Broad mechanical tread framed by the case, contrasting stepped moulding rather than Distortion's tread.
# A raised ramp catches the heel and seven robust moulded serrated bars run forwards, with slight chevron split.
y=-.131
slab([(.512,.146,.017,.029,-.10),(.529,.149,.019,.032,-.21),(.524,.144,.016,.047,-.26),
      (.505,.135,.015,.054,-.27)], [3,8,2],(None,3),y=y)
slab([(.489,.119,.016,.0543,-.27),(.493,.121,.015,.062,-.27),(.479,.115,.013,.067,-.27)], [3,4],(None,4),y=y)
for i in range(7):
    x=-.201+.067*i
    # bars lean inward slightly and have wider rounded foot contact at their high end.
    P=[];t=.010*(abs(i-3)/3)
    for w,h,r,zz in [(.030,.102,.008,.068),(.031,.100,.008,.073),(.026,.092,.008,.079)]:
        row=[]
        for a,b in rounded(w,h,r,x=x,y=y,steps=4):
            a+=(-.045 if i<3 else .045 if i>3 else 0)*(b-y)
            row.append((a,b,zz-(b-y)*.27))
        P.append(row)
    loft(P,[4,4],(None,4))
# Forged input socket, substantial side connector (original side jack kept, no cable added).
for s,yy in [(1,.061),(-1,.060)]:
    x=s*.291;z=-.029
    revol(x,yy,z,[(.032,0,0),(.039,.011,0),(.039,.021,0)], [3,2],(None,2),24,axis=s)
    revol(x,yy,z,[(.029,.020,0),(.032,.025,0),(.032,.036,0),(.029,.040,0)],[2,2,2],(None,2),6,.22,axis=s)
    revol(x,yy,z,[(.026,.040,0),(.025,.046,0),(.028,.048,0),(.027,.051,0),(.016,.051,0),(.014,.045,0),(.014,.031,0)],
          [2,2,2,2,3,3],(None,3),24,axis=s)
# Six mechanical fasteners on face rim / base; slotted nickel heads separate from shell.
for x in [-.262,.262]:
    for y in [-.174,.182]:
        z=.040+y*.018
        revol(x,y,z,[(.0105,0,0),(.0105,.002,0),(.0085,.004,0)],[3,2],(None,2),18)
        pts=[(x+u,y+v,z+.0042) for u,v in [(-.005,-.0012),(.005,-.0012),(.005,.0012),(-.005,.0012)]];a=len(vs);vs.extend(pts);face(range(a,a+4),3)
# Existing torn tape on rear cover, no invented sticker/logo or extraneous decal.
P=[(-.114,-.115),(-.091,-.118),(-.073,-.112),(-.018,-.116),(.032,-.111),(.090,-.115),(.112,-.099),(.107,-.078),(.117,-.048),(.088,-.049),(.030,-.043),(-.055,-.046),(-.105,-.050),(-.114,-.066)]
loft([[(a,b,-.1066) for a,b in P],[(a,b,-.109+.001*math.sin(50*a)) for a,b in P]],[5],(None,5))
mesh=bpy.data.meshes.new('OctaverController');mesh.from_pydata(vs,[],fs);mesh.update()
obj=bpy.data.objects.new('Octaver',mesh);bpy.context.collection.objects.link(obj)
tiles=[(4,4,1020,508),(4,516,252,764),(260,516,508,764),(516,516,764,764),(772,516,1020,764),(4,772,252,1020),(260,772,508,1020),(516,772,764,1020),(772,772,1020,1020)]
uv=mesh.uv_layers.new(name='OctaverAtlas')
for f,k in zip(mesh.polygons,groups):
    l,t,r,b=tiles[k]
    for j in f.loop_indices:
        p=mesh.vertices[mesh.loops[j].vertex_index].co
        if k==0:a,c=p.x/.544+.5,p.y/.357+.5
        elif k==4:a,c=p.x/.60+.5,p.y/.46+.5
        elif abs(f.normal.z)>.57:a,c=p.x/.70+.5,p.y/.50+.5
        elif abs(f.normal.x)>abs(f.normal.y):a,c=p.y/.50+.5,p.z/.24+.5
        else:a,c=p.x/.70+.5,p.z/.24+.5
        uv.data[j].uv=((l+(r-l)*max(.003,min(.997,a)))/1024,1-(b-(b-t)*max(.003,min(.997,c)))/1024)
    f.use_smooth=len(f.vertices)==4 and k!=0
bm=bmesh.new();bm.from_mesh(mesh)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
for e in bm.edges:
    if e.is_manifold and e.calc_face_angle(0)>.44:e.smooth=False
bm.to_mesh(mesh);bm.free()
# Draw the wide original silhouette and dual rows towards the overhead gameplay view.
mesh.transform(Matrix.Rotation(math.radians(55),4,'X'))
mat=bpy.data.materials.new('FPR_Octaver');mat.diffuse_color=(.21,.31,.37,1);obj.data.materials.append(mat)
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},use_mesh_modifiers=True,
 axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
