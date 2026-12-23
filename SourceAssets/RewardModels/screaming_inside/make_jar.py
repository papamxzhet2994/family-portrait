"""FAMILY PORTRAIT / original handcrafted dark glazed jar with cork and tied worn seal.
One opaque URP Lit atlas material and one mesh. Blender 4.3.2, metres, -Y front (+Z Unity).
A shallow physical neck/base wall, grooved glaze, real paper edges and knotted fibre.
"""
from pathlib import Path
from math import *
import sys
import bpy,bmesh
from mathutils import Vector,Matrix
from mathutils.geometry import tessellate_polygon
sys.path.insert(0,str(Path(__file__).resolve().parent))
from design import ZMIN,ZMAX,RAD,trace
OUT=Path(__file__).resolve().parents[3]/'Assets/_Game/Resources/RewardModels/screaming_inside'
OUT.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
V=[];F=[];K=[];UV=[]
def v(p):V.append(tuple(p));return len(V)-1
def face(indices,k,raw=None):
    F.append(tuple(indices));K.append(k);UV.append(raw)
def rings(rows,k,sweep=False,caps=True,uved=False):
    ids=[[v(p) for p in row] for row in rows];R=len(rows);N=len(rows[0]);Q=R if sweep else R-1
    for j in range(Q):
        for i in range(N):
            j2=(j+1)%R;q=(i+1)%N
            tex=[(i/N,j/Q),((i+1)/N,j/Q),((i+1)/N,(j+1)/Q),(i/N,(j+1)/Q)] if uved else None
            face((ids[j][i],ids[j][q],ids[j2][q],ids[j2][i]),k[j] if isinstance(k,list) else k,tex)
    if caps and not sweep:
        for j in (0,-1):
            row=ids[j];center=v(sum((Vector(V[i]) for i in row),Vector((0,0,0)))/N)
            for i,a in enumerate(row):face((a,row[(i+1)%N],center),k[0 if j==0 else -1] if isinstance(k,list) else k)
# Continuous thick-walled vessel: rounded square handmade body, knuckled base, curved shoulder,
# neck lip and shallow true internal neck cavity beneath the cork. A sealed opaque vessel,
# suitable for the existing runtime which uses normal depth testing/order.
def sp(x,k):return copysign(abs(x)**k,x)
profiles=[
 (-.222,.096,.096,.87),(-.222,.120,.116,.83),(-.216,.135,.130,.77),
 (-.205,.143,.137,.74),(-.192,.150,.142,.72),(-.176,.154,.146,.72),
 (-.146,.156,.148,.71),(-.105,.157,.148,.71),(-.049,.157,.149,.71),
 (.004,.157,.150,.73),(.059,.154,.148,.77),(.091,.147,.141,.80),
 (.116,.134,.127,.86),(.133,.117,.112,.91),(.150,.098,.094,.96),
 (.165,.080,.078,1.),(.181,.074,.073,1.),(.208,.073,.072,1.),
 (.221,.079,.077,1.),(.230,.084,.082,1.),(.237,.081,.079,1.),
 (.241,.071,.070,1.),(.235,.062,.060,1.),(.211,.061,.059,1.),
 (.184,.061,.059,1.),(.170,.058,.056,1.)]
def outer_profile(z):
    # Interpolate radial profile, monotonic in outer z; scratch only uses body region.
    for a,b in zip(profiles[:21],profiles[1:21]):
        if a[0]<=z<=b[0] and b[0]>a[0]:
            f=(z-a[0])/(b[0]-a[0]);return tuple((1-f)*a[i]+f*b[i] for i in range(1,4))
    return profiles[8][1:]
sample=[trace(i/160) for i in range(161)]
seg=[(Vector((a*RAD,z)),Vector((b*RAD,w))) for (a,z),(b,w) in zip(sample,sample[1:])]
def scratch(a,z):
    if not (a>3*pi/2-.84 and a<3*pi/2+.84 and -.075<z<.135):return 0.
    p=Vector((a*RAD,z));d=1.
    for A,B in seg:
        C=B-A;u=max(0,min(1,(p-A).dot(C)/C.length_squared))
        d=min(d,(p-(A+C*u)).length)
    return .0045*exp(-((d/.009)**2))
def outer(a,z,w,d,k,groove=True):
    # Handmade slight off-axis lip. Upper throat remains round to hold stopper.
    f=max(0,min(1,(z+.222)/.46));wave=.0024*cos(3*a+4*f)+.0018*sin(7*a-6*f)
    wave*=max(.15,sin(pi*f)) if f>.08 else .35
    sc=scratch(a,z) if groove else 0
    x=(w+wave-sc)*sp(cos(a),k)+.005*f*f
    y=(d+.82*wave-sc)*sp(sin(a),k)-.0025*f
    return (x,y,z+.0017*sin(4*a+f)*sin(pi*f))
# Add extra axial rings only in the scratched body. Both topological depression and atlas follow
# the identical mathematical trajectory; every polygon has usable UVs at the circumference seam.
entries=[p for p in profiles if p[0]<-.125]
entries.extend((z,*outer_profile(z)) for z in [ -.122+i*.0072 for i in range(33) ])
entries.extend(p for p in profiles[12:] if p[0]>=.116)
# Ensure true increasing outer profile then internal return. Remove duplicated axial levels if any.
# Highest calculated sampled body z=.1084; join onto .116 shoulder.
N=84;rows=[]
for z,w,d,k in entries:
    rows.append([outer(pi/2+2*pi*i/N,z,w,d,k,groove=w>.1 and z<.12) for i in range(N)])
ids=[[v(p) for p in row] for row in rows]
for j in range(len(rows)-1):
    z0=entries[j][0];z1=entries[j+1][0];kind=1 if max(z0,z1)<-.188 else 0
    t0=(z0-ZMIN)/(ZMAX-ZMIN);t1=(z1-ZMIN)/(ZMAX-ZMIN)
    for i in range(N):
        q=(i+1)%N
        face((ids[j][i],ids[j][q],ids[j+1][q],ids[j+1][i]),kind,
             [(i/N,t0),((i+1)/N,t0),((i+1)/N,t1),(i/N,t1)])
# Hermetic base and internal dark bottom of the neck.
for j,k in [(0,1),(-1,1)]:
    row=ids[j];center=v(sum((Vector(V[i]) for i in row),Vector((0,0,0)))/N-Vector((0,0,.001 if j==0 else .004)))
    for i,a in enumerate(row):face((a,row[(i+1)%N],center),k)
# Cork, with individual taper and chipped head. Nested in the genuine ceramic neck.
rows=[]
for j,(z,r) in enumerate([(.192,.055),(.203,.057),(.223,.061),(.243,.065),(.254,.071),(.269,.070),(.279,.065),(.283,.056)]):
    row=[]
    for i in range(40):
        a=2*pi*i/40;dent=.002*sin(a*7+j*.8)+.0015*cos(a*3+1)
        chip=max(0,1-abs(a-.78)/.22)*.008 if j>=6 else 0
        row.append((.006+(r+dent-chip*.25)*cos(a),-.002+(r+.7*dent-chip*.2)*sin(a),z-chip+.0016*sin(a*6)*j/7))
    rows.append(row)
rings(rows,[2,2,2,2,2,2,3],caps=True,uved=True)
# Stiff dried paper sealing band; separate top and bottom deformed ring profiles,
# a missing corner and jagged fraying edge. No new wording/graphics.
def seal(a,t):
    # top near lip, lower edge irregular separate tear and downward kink
    a0=a%(2*pi);tear=max(0,1-abs(a0-5.3)/.55)*(.020+.005*sin(37*a))
    z=.249-(.039+.007*sin(a*5+1.2)+.004*cos(a*11))*t-tear*t*t
    # The paper lies outside the thick curved lip, never intersects its glaze.
    nr=outer_profile(max(.170,min(.236,z)))[0] if z<=.237 else .080
    r=max(.078,nr+.0055)+.0015*cos(9*a+3*t)*sin(pi*t)+.0012*sin(13*a)*t*t
    # paper curls out at the torn front flap
    r+=.008*max(0,1-abs(a0-5.3)/.48)*t*t
    return Vector((.005+r*cos(a),-.002+r*sin(a),z))
outerrows=[];innerrows=[];Nseal=48
for j in range(6):
    t=j/5
    row=[seal(2*pi*i/Nseal,t) for i in range(Nseal)]
    outerrows.append(row)
    innerrows.append([p-Vector((cos(2*pi*i/Nseal),sin(2*pi*i/Nseal),0))*.0016 for i,p in enumerate(row)])
rings(outerrows+list(reversed(innerrows)),[4]*5+[5]+[5]*5+[5],True,False,True)
def swept(pp,rrad,k,n=8,loop=False):
    ps=[Vector(p) for p in pp];rows=[];u=None
    for i,c in enumerate(ps):
        t=(ps[(i+1)%len(ps)]-ps[(i-1)%len(ps)] if loop else ps[min(i+1,len(ps)-1)]-ps[max(0,i-1)]).normalized()
        if u is None:u=t.orthogonal().normalized()
        u=(u-t.dot(u)*t).normalized()
        if u.length<.05:u=t.orthogonal().normalized()
        b=t.cross(u);a,h=rrad[i] if isinstance(rrad,list) else (rrad,rrad)
        rows.append([c+a*cos(2*pi*q/n)*u+h*sin(2*pi*q/n)*b for q in range(n)])
    rings(rows,k,loop,not loop)
# A real tied hemp winding under the seal, three asymmetrical wraps and crossed knot.
threadRadius=.0835
for j in range(3):
    ps=[]
    for i in range(50):
        a=2*pi*i/50
        ps.append((.005+(threadRadius+.0013*sin(a*5+j))*cos(a),-.002+(threadRadius+.0013*sin(4*a+j))*sin(a),
                   .185+j*.0050+.0025*sin(a+j*.8)))
    swept(ps,.0032,6,7,True)
# Tie centres on the front right; crossed loops of coarse cord emerge physically out of winding.
knot=Vector((.061,-.068,.190))
for flip in (-1,1):
    ps=[]
    for i in range(28):
        t=2*pi*i/28
        ps.append(knot+Vector((.010*flip*cos(t),-.003+.008*sin(t),.007*sin(t+flip)+.003*cos(2*t))))
    swept(ps,.0034,6,7,True)
# Small curved fibres on the split knot end; restrained amounts, no loose decoration.
tails=[
    [( .061,-.071,.190),(.070,-.088,.183),(.092,-.102,.168),(.102,-.105,.156)],
    [(.064,-.070,.190),(.078,-.082,.182),(.091,-.086,.171),(.094,-.093,.165)]]
for j,p in enumerate(tails):
    swept(p,[ (.0033,.0033),(.0032,.0030),(.0027,.0025),(.0020,.0020)],6,8)
    q=Vector(p[-1])
    for n in range(3):
        swept([q,q+Vector((.003*n-.002,-.004,.003*n-.006))],.00065,6,5)
# Separate ragged strip of folded cloth, sagging down around shoulder, with visible weave.
# Cross section follows realistic cloth twist, thickness ~1.5 mm. Free end torn and uneven.
def path(t):
    return Vector((.065+.055*t+.010*sin(pi*t),-.071-.064*t+.007*sin(8*t),.182-.108*t+.016*sin(pi*t)))
rows=[];R=25
for i in range(R):
    t=i/(R-1);p=path(t);tan=(path(min(1,t+.005))-path(max(0,t-.005))).normalized()
    w=Vector((.83,.56,.05));w=(w-w.dot(tan)*tan).normalized();h=tan.cross(w)
    angle=.58*sin(pi*t)+.13*t;u=w*cos(angle)+h*sin(angle);n=tan.cross(u).normalized()
    wide=.025*(.75+.25*sin(pi*t)**.7)
    row=[]
    for a,z in [(-.5,.20),(-.44,.55),(.44,.55),(.5,.2),(.5,-.2),(.44,-.55),(-.44,-.55),(-.5,-.2)]:
        rr=p+u*wide*a+n*.0019*z+n*.0015*sin(pi*t*3)*cos(a*pi)
        if i==R-1:rr-=tan*.007*(1-2*abs(a))
        row.append(rr)
    rows.append(row)
rings(rows,7,False,True,True)
# Build one renderer, one UV atlas: choose true cylindrical coordinates on body for spiral,
# other pieces use fabric-specific supplied coordinates or projected abrasion-resistant atlas UVs.
mesh=bpy.data.meshes.new('ScreamingInside');mesh.from_pydata(V,[],F);mesh.update()
obj=bpy.data.objects.new('ScreamingInside',mesh);bpy.context.collection.objects.link(obj)
m=bpy.data.materials.new('FPR_ScreamingInside');mesh.materials.append(m)
uv=mesh.uv_layers.new(name='SurfaceAtlas')
for p,k,raw in zip(mesh.polygons,K,UV):
    n=p.normal;mode=2 if abs(n.z)>.66 else 0 if abs(n.x)>abs(n.y) else 1
    for i,loop in enumerate(p.loop_indices):
        point=mesh.vertices[mesh.loops[loop].vertex_index].co
        if raw is not None:s,t=raw[i];s=.035+.93*s;t=.035+.93*t
        else:
            a,b=((point.x,point.y) if mode==2 else (point.y,point.z) if mode==0 else (point.x,point.z))
            s=.5+a/.40;t=.48+b/.61
        uv.data[loop].uv=((k%2+max(.035,min(.965,s)))/2,(k//2+max(.035,min(.965,t)))/4)
    p.use_smooth=True
bm=bmesh.new();bm.from_mesh(mesh)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
for e in bm.edges:
    if e.is_manifold and e.calc_face_angle(0)>1.05:e.smooth=False
bm.to_mesh(mesh);bm.free()
# Slight backward tilt (front points toward overhead camera) remains within original pickup bounds.
mesh.transform(Matrix.Rotation(radians(-23),4,'X'))
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},
  use_mesh_modifiers=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',
  bake_space_transform=True,mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
