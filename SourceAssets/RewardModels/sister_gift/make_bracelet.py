"""Original FAMILY PORTRAIT keepsake. Blender 4.3: blender -b -P make_bracelet.py.
Sixteen drilled handmade beads, rose clay heart with a real attached loop, folded thin
envelope/letter and knotted cord. Single UV'd mesh and single URP-mapped atlas material.
Blender -Y = Unity +Z front; horizontal gift, original pivot untouched.
"""
from pathlib import Path
from math import *
import random
import bpy,bmesh
from mathutils import Vector,Matrix
OUT=Path(__file__).resolve().parents[3]/'Assets/_Game/Resources/RewardModels/sister_gift'
OUT.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
rng=random.Random(3107)
V=[];F=[];K=[];UV=[]
def v(p):
    V.append(tuple(p));return len(V)-1
def face(indices,k,raw=None):
    F.append(indices);K.append(k);UV.append(raw)
def rings(rows,k,sweep=False,caps=True,uv=True):
    ids=[[v(p) for p in row] for row in rows];R=len(rows);N=len(rows[0]);Q=R if sweep else R-1
    for j in range(Q):
        for i in range(N):
            row2=(j+1)%R;q=(i+1)%N
            tex=[(i/N,j/Q),((i+1)/N,j/Q),((i+1)/N,(j+1)/Q),(i/N,(j+1)/Q)] if uv else None
            face((ids[j][i],ids[j][q],ids[row2][q],ids[row2][i]),k,tex)
    if caps and not sweep:
        for j in [0,-1]:
            row=ids[j];center=v(sum((Vector(V[i]) for i in row),Vector((0,0,0)))/N)
            for i,a in enumerate(row):face((a,row[(i+1)%N],center),k)
def tube(p,r,k,N=7,loop=False):
    p=[Vector(x) for x in p];rows=[];u=None
    for j,c in enumerate(p):
        t=(p[(j+1)%len(p)]-p[(j-1)%len(p)] if loop else p[min(j+1,len(p)-1)]-p[max(0,j-1)]).normalized()
        if u is None:u=t.orthogonal().normalized()
        u=(u-t.dot(u)*t).normalized()
        if u.length<.05:u=t.orthogonal().normalized()
        w=t.cross(u);rows.append([c+r*(cos(i*2*pi/N)*u+sin(i*2*pi/N)*w) for i in range(N)])
    rings(rows,k,loop,not loop,False)
def all_paper(x,y):return .0028*sin(10*x+6*y)+.0023*cos(18*y-3*x)+.0045*(x+.10)**2
# Folded stationery is deliberately thin, each flap is a separate surface with a real edge.
# The corners are not right angles; the original envelope is about .62 x .47 m.
def sheet(rows,k,offset=.0019,edge=None):
    m=len(rows);n=len(rows[0]);ids=[[v(p) for p in row] for row in rows]
    low=[[v(Vector(p)-Vector((0,0,offset))) for p in row] for row in rows]
    for layer in (ids,low):
        for j in range(m-1):
            for i in range(n-1):
                face((layer[j][i],layer[j][i+1],layer[j+1][i+1],layer[j+1][i]),k)
    border=[*[(0,i) for i in range(n)],*[(j,n-1) for j in range(1,m)],*[(m-1,i) for i in range(n-2,-1,-1)],*[(j,0) for j in range(m-2,0,-1)]]
    for (j,i),(a,b) in zip(border,border[1:]+border[:1]):
        face((ids[j][i],ids[a][b],low[a][b],low[j][i]),k if edge is None else edge)
def lerp(a,b,t):return a+(b-a)*t
def quad(corners,k,steps=9,bulge=.0,edge=None):
    p0,p1,p2,p3=[Vector(p) for p in corners];rows=[]
    for j in range(steps+1):
        t=j/steps;r=[]
        for i in range(steps+1):
            s=i/steps;pt=lerp(lerp(p0,p1,s),lerp(p3,p2,s),t);pt.z+=all_paper(pt.x,pt.y)+bulge*sin(pi*s)*sin(pi*t)
            r.append(pt)
        rows.append(r)
    sheet(rows,k,offset=.0018,edge=edge)
def flap(a,b,peak,k,w=.048,bulge=.007):
    a,b,p=map(Vector,(a,b,peak));perp=(b-a).normalized().cross(Vector((0,0,1)));rows=[]
    for j in range(8):
        t=j/7;r=[]
        for i in range(15):
            u=i/14;center=lerp(a,b,u);pt=lerp(center,p,t)+w*(u-.5)*t*(b-a).normalized()
            pt+=perp*sin(pi*u)*t*.003
            pt.z+=all_paper(pt.x,pt.y)+bulge*sin(pi*t)*sin(pi*u)
            r.append(pt)
        rows.append(r)
    sheet(rows,k,offset=.00165)
# Lower backing and tucked edge bands give the packet actual cavity space; not a pink slab.
quad([(-.309,-.216,-.041),(.315,-.207,-.041),(.308,.180,-.046),(-.302,.184,-.038)],0,10,.003)
quad([(-.309,-.216,-.033),(-.292,-.209,-.007),(-.284,.173,-.007),(-.302,.184,-.033)],0,8)
quad([(.297,-.21,-.007),(.315,-.207,-.033),(.308,.18,-.037),(.287,.17,-.008)],0,8)
quad([(-.309,-.216,-.033),(.315,-.207,-.033),(.297,-.192,-.006),(-.293,-.194,-.006)],0,10,.003)
# Unsealed lid folded away at the mouth, behind the emerging sheet.
flap((-.301,.183,-.038),(.307,.18,-.040),(.013,.263,-.010),1,w=.10,bulge=.008)
# Message inside remains unlettered, avoiding adding new story/canon.
# Its old folded edge is actual geometry, a single piece of paper emerging from the pocket.
def note(u,t):
    x=lerp(-.249,.243,u)+.021*t
    y=lerp(-.14,.239,t)+.024*(u-.5)
    z=-.019+.019*t+all_paper(x,y)+.0065*exp(-((t-.72)/.034)**2)+.005*u*u*t
    z+=.018*max(0,(t-.90)/.10)**2*u**4 # curled far corner
    return (x,y,z)
sheet([[note(i/18,j/15) for i in range(19)] for j in range(16)],2,offset=.0015)
# The envelope's side and lower flaps: physical overlaps and shadowed fold seams.
flap((-.307,-.214,-.010),(-.300,.181,-.012),(.065,-.010,-.004),0,w=.116,bulge=.005)
flap((.307,.181,-.014),(.314,-.208,-.008),(-.067,-.024,-.002),0,w=.12,bulge=.004)
flap((-.306,-.211,-.003),(.314,-.204,-.005),(.008,.066,.013),1,w=.19,bulge=.004)
# Outline the two folded edges using a narrow rolled paper-thickness strip, not a graphic overlay.
def edge_strip(a,b,height):
    A,B=Vector(a),Vector(b)
    rows=[]
    for j in range(28):
        t=j/27;pt=lerp(A,B,t);pt.z+=all_paper(pt.x,pt.y)+height*sin(pi*t)
        rows.append([pt,pt+Vector((0,0,-.0022)),pt+Vector((0,-.0021,0))])
    rings(rows,0,caps=True,uv=False)
edge_strip((-.306,-.211,-.003),(-.087,.065,.013),.0025)
edge_strip((.314,-.204,-.005),(.103,.065,.013),.0025)
# The collapsed string forms an irregular oblong ring, it is visible between the drilled beads.
N=16
def cordpos(a):
    rx=.219*(1+.035*sin(a*3+1.2));ry=.153*(1+.049*cos(a*4+1))
    return Vector((rx*cos(a)+.002*sin(3*a),ry*sin(a)+.012+.008*sin(3*a+.3),.038+.003*sin(4*a+1.5)+.004*cos(a)))
phi=[2*pi*(i+.50)/N+.018*sin(i*1.7) for i in range(N)]
tube([cordpos(2*pi*i/96) for i in range(96)],.0045,7,9,loop=True)
# Beads (handturned/unglazed facets under paint): through-hole is explicitly modelled.
for j,a in enumerate(phi):
    c=cordpos(a);axis=(cordpos(a+.012)-cordpos(a-.012)).normalized()
    up=Vector((0,0,1));up=(up-up.dot(axis)*axis).normalized();side=axis.cross(up)
    prev=cordpos(phi[j-1]);nxt=cordpos(phi[(j+1)%N])
    gap=min((c-prev).length,(c-nxt).length)
    half=min(gap*.42,.038)*rng.uniform(.90,1.02)
    radius=rng.uniform(.028,.033)
    hole=.0080+rng.random()*.0012
    kind=[4,3,5,3][j%4]
    # Alternating lentils and barrel beads, with imperfect shoulders and rolled hole exits.
    if j%4==0:
        pr=[(-1,.0),(-1,.38),(-.92,.76),(-.60,1.),(0,1.04),(.58,.98),(.89,.71),(1,.40),(1,.0)]
    elif j%2==0:
        pr=[(-1,.0),(-1,.32),(-.96,.55),(-.65,.91),(0,1.02),(.59,.87),(.94,.56),(1,.38),(1,0)]
    else:
        pr=[(-1,.0),(-1,.69),(-.84,.85),(-.53,1.01),(0,1.00),(.50,.96),(.83,.82),(1,.65),(1,0)]
    rows=[]
    for k,(local,coef) in enumerate(pr):
        row=[]
        for i in range(16):
            r=2*pi*i/16
            off=sin(3*r+j*.66)*.044+cos(5*r+j*.9)*.026
            scale=(hole if k in (0,len(pr)-1) else max(hole+.002,coef*radius)*(1+off))
            # Some beads are compressed and slightly flattened by hand.
            h=scale*(.86+.044*sin(j*1.3))
            delta=local*half + (.0008 if k not in (0,len(pr)-1) else 0)*cos(3*r+j)
            row.append(c+axis*delta+scale*sin(r)*side+h*cos(r)*up)
        rows.append(row)
    # close the skin with inner cylindrical bore (last ring connects to first).
    rings(rows,kind,sweep=True,caps=False)
# The fired terracotta heart replaces both rectangular "love charm" blocks with readable lobes.
# An uneven handmade polished bezel, gentle doming and chip at the right shoulder.
center=Vector((-.006,-.226,.022));Nheart=40;pts=[]
for i in range(Nheart):
    a=2*pi*i/Nheart
    x=.068*sin(a)**3
    y=(13*cos(a)-5*cos(2*a)-2*cos(3*a)-cos(4*a))*.0041
    uneven=1+.022*sin(3*a+1)+.016*cos(8*a)
    x*=uneven;y*=uneven
    if .45<a<1.10:
        amp=max(0,1-abs(a-.78)/.33)*.004
        x-=amp;y-=amp*.4
    pts.append((x,y))
rows=[]
for f,z in [(.70,-.012),(.91,-.009),(1.,-.003),(.987,.005),(.88,.012),(.36,.019),(.035,.021)]:
    rows.append([center+Vector((x*f,y*f,z+.002*sin(i*2*pi/Nheart))) for i,(x,y) in enumerate(pts)])
rings(rows,6,False,True,False)
# Knotted attaching thread runs through a waxed-fibre loop at the notch of the charm.
tube([(center.x+.012*cos(a),center.y+.031+.015*sin(a),.048+.004*sin(a)) for a in [2*pi*i/24 for i in range(24)]],.0032,7,8,loop=True)
# A slim loop from the gap between the two front beads to the charm's notch.
tube([(-.016,-.145,.046),(-.024,-.158,.048),(-.019,-.176,.038),(-.009,-.199,.035),(.004,-.191,.037),(.012,-.168,.041),(.008,-.148,.046)],.0037,7,7)
# Real short knot and folded tail on a gap along the side of the loop, avoiding extra ornaments.
kn=cordpos(2*pi*7.5/16)
tube([kn+Vector((.008*cos(a),.006*sin(a),.004+.005*sin(2*a))) for a in [2*pi*i/24 for i in range(24)]],.0038,7,7,loop=True)
tube([kn,kn+Vector((.006,.013,.004)),kn+Vector((.019,.021,.002)),kn+Vector((.024,.033,-.006))],.0034,7)
mesh=bpy.data.meshes.new('Keepsake');mesh.from_pydata(V,[],F);mesh.update()
obj=bpy.data.objects.new('SisterGift',mesh);bpy.context.collection.objects.link(obj)
m=bpy.data.materials.new('FPR_SisterGift');mesh.materials.append(m)
uv=mesh.uv_layers.new(name='SurfaceAtlas')
for p,k,raw in zip(mesh.polygons,K,UV):
    for i,loop in enumerate(p.loop_indices):
        point=mesh.vertices[mesh.loops[loop].vertex_index].co
        if raw is not None:s,t=raw[i];s=.08+.84*s;t=.15+.70*t
        elif k<=2:s=.5+point.x/.74;t=.49+point.y/.66
        elif k==6:s=.5+(point.x-center.x)/.16;t=.5+(point.y-center.y)/.20
        else:s=.5+point.x/.76;t=.5+point.y/.62
        s=max(.045,min(.955,s));t=max(.045,min(.955,t))
        uv.data[loop].uv=((k%2+s)/2,(k//2+t)/4)
    p.use_smooth=True
bm=bmesh.new();bm.from_mesh(mesh)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
for e in bm.edges:
    if e.is_manifold and e.calc_face_angle(0)>1.05:e.smooth=False
bm.to_mesh(mesh);bm.free()
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},
  use_mesh_modifiers=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',
  bake_space_transform=True,mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
