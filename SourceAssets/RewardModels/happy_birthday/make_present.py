"""FAMILY PORTRAIT / original old wrapped birthday keepsake. Blender 4.3.
Asymmetric carton with thin folded/torn paper, closed crossed cloth bands, twisted open
bow loops, waxed knot, clipped perforated hanging tag. All metres; Blender -Y = Unity +Z.
"""
from pathlib import Path
from math import *
import bpy,bmesh
from mathutils import Vector
from mathutils.geometry import tessellate_polygon
OUT=Path(__file__).resolve().parents[3]/'Assets/_Game/Resources/RewardModels/happy_birthday'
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
def rr(w,d,r,steps=6):
    p=[]
    for cx,cy,start in [(w-r,d-r,0),(-w+r,d-r,90),(-w+r,-d+r,180),(w-r,-d+r,270)]:
        for i in range(steps):
            phi=radians(start+90*i/(steps-1));p.append((cx+r*cos(phi),cy+r*sin(phi)))
    return p
def damage(x,y):
    # Crushed right-front corner pushes in and folds down from the lid.
    return exp(-((x-.175)/.068)**2-((y+.157)/.066)**2)
def bodypt(x,y,z):
    w=max(0,min(1,(z+.17)/.29));f=damage(x,y)*w
    return (x-.019*f+.002*sin(17*y+8*w)*sin(pi*w),y+.011*f+.002*sin(23*x-4*w)*sin(pi*w),
            z-.016*f+.004*sin(12*x+3*y)*sin(pi*w))
# Cardboard sides under taut paper. Actual worn folded edge and asymmetric shape,
# rather than a bevelled cube that hides a wrapped packet.
profiles=[(-.176,.162,.141,.012),(-.167,.174,.151,.010),(-.143,.176,.153,.008),
          (-.090,.177,.154,.009),(-.035,.176,.155,.010),(.023,.177,.153,.009),
          (.072,.176,.152,.011),(.097,.172,.149,.010),(.102,.161,.140,.010)]
rings([[bodypt(x,y,z) for x,y in rr(w,d,r)] for z,w,d,r in profiles],
      [2,0,0,0,0,0,0,1],caps=True)
# Wrapping flaps fold across both end faces, with actual paper thickness and a slightly raised hem.
# A gently buckled thin paper panel is constructed as closed triangle-loft surfaces.
def panel(rows,k,offset,edge):
    m=len(rows);n=len(rows[0])
    top=[[v(p) for p in row] for row in rows];low=[[v(Vector(p)+Vector(offset(p) if callable(offset) else offset)) for p in row] for row in rows]
    for layer in (top,low):
        for j in range(m-1):
            for i in range(n-1):face((layer[j][i],layer[j][i+1],layer[j+1][i+1],layer[j+1][i]),k)
    border=[*[(0,i) for i in range(n)],*[(j,n-1) for j in range(1,m)],*[(m-1,i) for i in range(n-2,-1,-1)],*[(j,0) for j in range(m-2,0,-1)]]
    for (j,i),(a,b) in zip(border,border[1:]+border[:1]):face((top[j][i],top[a][b],low[a][b],low[j][i]),edge)
def end_fold(sign,flip):
    # Triangular folded end, narrowing towards middle but never to a zero-length edge.
    rows=[]
    for j in range(11):
        t=j/10;row=[]
        for i in range(15):
            u=i/14
            y=(flip*.142*(1-t))+.008*flip*t+(.004+.003*(1-t))*sin(pi*u)
            z=(-.165+.252*u)*(1-t)+(-.035+.010*(u-.5))*t
            y+=.005*sin(4*pi*u)*sin(pi*t)
            x=sign*(.177+.003+.0025*sin(pi*t)*sin(pi*u))
            bx,by,bz=bodypt(x,y,z)
            row.append((bx,by,bz))
        rows.append(row)
    panel(rows,2,(-.00175*sign,0,0),7)
for side in (-1,1):
    for flip in (-1,1):end_fold(side,flip)
# Front-facing compressed paper crease: jagged actual fold, not painted lines.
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
crease=[]
for i in range(16):
    f=i/15;p=Vector(bodypt(.164-.077*f,-.155,.076-.070*f))
    p.y-=.0010;p.x+=.0015*sin(f*pi*3);crease.append(p)
swept(crease,.00155,2,6)
# The deformed carton lid. Paper over the lid remains one thin skin, the torn corner exposes actual kraft.
def lidpt(x,y,z):
    f=damage(x,y)
    return (x-.015*f+ .0025*sin(y*13),y+.010*f,z+.012*(x/.188)-.023*f+.0035*sin(14*y+5*x))
# underlying kraft lid with narrow folded rim around its sides, dark seam below
L=[(.091,.186,.160,.010),(.100,.189,.164,.009),(.134,.190,.164,.010),(.146,.186,.161,.011)]
rings([[lidpt(x,y,z) for x,y in rr(w,d,r)] for z,w,d,r in L],[1,1,1],caps=True)
# Side wrapping, preserving raw cardboard at the torn front-right corner.
# Build a closed thin band using the same lid edge deformations; torn section falls away.
corner=rr(.191,.166,.010,9);side_ring=[]
for i,p in enumerate(corner):
    a=Vector(p);b=Vector(corner[(i+1)%len(corner)])
    steps=max(1,ceil((b-a).length/.019))
    for j in range(steps):side_ring.append(tuple(a+(b-a)*j/steps))
N=len(side_ring);reg=[]
for i,(x,y) in enumerate(side_ring):
    if not (x>.119 and y<-.094):reg.append(i)
# One continuous arc (gap only at damaged corner). rotate list around gap so no fake bridged seam.
start=next(i for i in range(N) if i in reg and (i-1)%N not in reg)
sel=[];j=start
while j in reg:
    sel.append(j);j=(j+1)%N
rows=[]
for k in range(8):
    t=k/7;row=[]
    for idx in sel:
        x,y=side_ring[idx]
        z=.098+.050*t+.002*sin(idx*.65)*t
        row.append(lidpt(x+.001*sin(idx),y,z))
    rows.append(row)
panel(rows,0,lambda p:Vector((-p[0],-p[1],0)).normalized()*.00165,7)
# Top paper polygon cropped along real irregular tear at the right-front edge. Shape the boundary
# with attached frayed edge/curl, slightly lifting away from exposed raw carton.
top=rr(.188,.162,.010,7)
# replace complete front-right corner and front/right edge with an irregular torn contour.
# loop path: start just past torn corner on right edge, go round three corners to torn edge.
top=[(.188,-.082),*top[:18],(-.177,-.162),(.092,-.162),
     (.103,-.154),(.099,-.145),(.119,-.147),(.126,-.133),(.139,-.132),
     (.133,-.118),(.154,-.118),(.157,-.102),(.172,-.104),(.175,-.087)]
# Filter duplicates from rr subset, and preserve counterclockwise outlines.
clean=[]
for p in top:
    if not clean or (Vector(p)-Vector(clean[-1])).length>.00005:clean.append(p)
top=clean
# Top polygons need real thickness and correspond to the crumpled shell.
def sheet_polygon(coords,ptfunc,k,edge):
    outer=[ptfunc(x,y,i) for i,(x,y) in enumerate(coords)]
    low=[Vector(p)-Vector((0,0,.00120)) for p in outer]
    ids=[v(p) for p in outer];lids=[v(p) for p in low]
    src=[Vector(p) for p in outer];tris=tessellate_polygon([src])
    key={tuple(p):i for i,p in enumerate(src)}
    for t in tris:
        inds=[p if isinstance(p,int) else key[tuple(p)] for p in t]
        face([ids[i] for i in inds],k);face([lids[i] for i in inds],k)
    for i in range(len(ids)):
        q=(i+1)%len(ids);face((ids[i],ids[q],lids[q],lids[i]),edge)
    return outer
def toppt(x,y,i):
    curl=(.005+.004*sin(i*1.9)) if i>=len(top)-10 else 0
    return lidpt(x,y,.150+curl)
outer=sheet_polygon(top,toppt,0,7)
# Hand-torn edge: restrained exposed cream fibres, attached to rough contour, rather than confetti.
for i in range(len(top)-9,len(top)-1):
    a=Vector(outer[i]);b=Vector(outer[i+1]);c=(a+b)*.5
    direction=(b-a).normalized();out=Vector((direction.y,-direction.x,0))
    swept([a,c+out*.0007,b],.00115,7,5)
    if i%2==0:
        r=c+out*.0035+Vector((0,0,.0018))
        swept([c,r],.00052,7,5)
# Closed fabric bands crossing lid and wrapping four sides. Eight cross-section vertices:
# rounded selvedge and real thickness, mildly varying width and weave.
def interp(points,t,loop=False):
    P=[Vector(p) for p in points];n=len(P)
    j=int(t);u=t-j
    def q(i):return P[i%n] if loop else P[min(n-1,max(0,i))]
    p0,p1,p2,p3=[q(i) for i in (j-1,j,j+1,j+2)]
    return .5*((2*p1)+(-p0+p2)*u+(2*p0-5*p1+4*p2-p3)*u*u+(-p0+3*p1-3*p2+p3)*u*u*u)
def ribbon(points,width,thick,axis=(1,0,0),loop=False,twist=0,wobble=.07,k=3,tail=False,sub=3):
    n=len(points);steps=(n if loop else n-1)*sub
    p=[interp(points,j/sub,loop) for j in range(steps+(0 if loop else 1))];rows=[]
    for i,c in enumerate(p):
        t=i/steps;tan=(p[(i+1)%len(p)]-p[(i-1)%len(p)] if loop else p[min(i+1,len(p)-1)]-p[max(0,i-1)]).normalized()
        u=Vector(axis);u=(u-u.dot(tan)*tan).normalized()
        if u.length<.05:u=tan.orthogonal().normalized()
        b=tan.cross(u);ang=twist*sin(2*pi*t)+.18*twist*sin(pi*t);d=u*cos(ang)+b*sin(ang);h=tan.cross(d).normalized()
        w=width*(1+wobble*sin(3*pi*t+.3))
        if not loop and not tail:w*=.69+.31*sin(pi*t)**.68
        vtx=[(-.5,.20),(-.46,.56),(.46,.56),(.5,.2),(.5,-.2),(.46,-.56),(-.46,-.56),(-.5,-.2)]
        if tail and i==len(p)-1:
            # Last row has a scalloped frayed end, still a closed finite thickness strip.
            row=[c+w*a*d+thick*z*h-tan*.006*(1-2*abs(a)) for a,z in vtx]
        else:
            row=[c+w*a*d+thick*z*h+.002*sin(pi*a*2)*sin(2*pi*t)*h for a,z in vtx]
        rows.append(row)
    ids=[[v(x) for x in row] for row in rows]
    Q=len(rows) if loop else len(rows)-1
    for i in range(Q):
        q=(i+1)%len(rows)
        for j in range(8):
            k1=(j+1)%8;mat=k if j in (1,5) else 4
            # Actual woven UV width/length, separate edge maps.
            face((ids[i][j],ids[i][k1],ids[q][k1],ids[q][j]),mat,
                 [(j/8,i/Q),((j+1)/8,i/Q),((j+1)/8,(i+1)/Q),(j/8,(i+1)/Q)])
    if not loop:
        for row in (ids[0],ids[-1]):
            # 8-edge convex bevel profile; cap by n-gon triangulation, no degenerate centre fan.
            face(row,k)
# Two bands go all around carton/lid folds; only bow is open, with fabric sag.
a=[(-.005,-.151,-.180),(-.005,-.163,-.166),(-.003,-.158,-.104),(.001,-.157,-.025),
   (.004,-.157,.068),(.007,-.172,.104),(.008,-.169,.138),(.008,-.154,.159),
   (.006,-.084,.161),(.005,.0,.162),(.005,.091,.160),(.007,.154,.157),
   (.006,.168,.135),(.004,.164,.090),(.003,.158,.016),(.002,.158,-.090),
   (-.002,.154,-.164),(-.004,.139,-.180),(-.004,.047,-.181),(-.005,-.072,-.181)]
ribbon(a,.054,.003,(1,0,0),True,0.06,.035)
b=[(-.159,.008,-.180),(-.178,.008,-.163),(-.181,.008,-.080),(-.181,.006,.02),
   (-.180,.004,.087),(-.193,.003,.117),(-.192,.002,.138),(-.180,.001,.153),
   (-.102,.003,.159),(-.029,.001,.165),(.033,.001,.171),(.117,-.004,.173),
   (.173,-.006,.171),(.190,-.007,.145),(.192,-.007,.115),(.177,-.007,.076),
   (.179,-.007,-.030),(.180,-.007,-.132),(.172,-.007,-.166),(.151,-.007,-.179),
   (.060,-.004,-.180),(-.059,.001,-.181)]
ribbon(b,.051,.003,(0,1,0),True,.06,.035)
# Collapsed, unequal bow loops. Their holes have actual free space and twisted fabric shows both sides.
left=[(-.008,-.012,.179),(-.043,-.043,.193),(-.084,-.057,.221),(-.125,-.032,.221),
      (-.134,.008,.204),(-.105,.046,.183),(-.062,.046,.182),(-.018,.006,.178)]
right=[(.007,-.013,.179),(.047,-.054,.191),(.100,-.053,.202),(.138,-.017,.196),
       (.124,.021,.190),(.088,.046,.177),(.048,.034,.174),(.011,.013,.180)]
ribbon(left,.039,.0026,(0,0,1),False,.62,.18)
ribbon(right,.043,.0029,(0,0,1),False,-.85,.18)
# Two short separate draped tails; bent free ends read as cloth, not extra ribbons on the paper.
ribbon([(-.006,-.009,.181),(-.043,-.050,.176),(-.062,-.083,.165),(-.079,-.133,.154),(-.086,-.175,.126),(-.091,-.177,.095)],
       .037,.0026,(1,0,0),False,.31,.10,tail=True)
ribbon([(.010,.012,.180),(.042,.042,.173),(.077,.067,.164),(.112,.101,.158),(.138,.124,.152),(.155,.131,.149)],
       .035,.0026,(1,0,0),False,-.32,.11,tail=True)
# Original twine knot, physically wrapping the fabric pinch, then down into blank paper tag.
for j in range(3):
    swept([(.015*cos(t)+.003*j-.003,-.009+.0025*sin(2*t)+.009*sin(t),.181+.019*sin(t)+.002*j)
           for t in [2*pi*i/24 for i in range(24)]],.0025,6,6,loop=True)
# Perforated blank tag: clip four corners, grip hole near top left, gently curled and tilted.
tagcoords=[(-.050,-.030),(-.045,-.035),(.043,-.035),(.050,-.029),
           (.050,.025),(.041,.035),(-.043,.035),(-.050,.025)]
# subdivide each edge, obtaining a well-spaced inner ring and nondegenerate clipped corners
P=[]
for i, p in enumerate(tagcoords):
    a=Vector(p);b=Vector(tagcoords[(i+1)%len(tagcoords)])
    for k in range(3):P.append(a+(b-a)*k/3)
hole=Vector((-.030,.020));inr=[]
for p in P:inr.append(hole+(p-hole).normalized()*.006)
ang=radians(-17)
def tagpt(p,thick=0):
    x,z=p;X=.104+x*cos(ang)-z*sin(ang);Z=.036+x*sin(ang)+z*cos(ang)
    Y=-.186-.006*(x/.05)-.005*(1-z/.035)+.003*cos(x*36)+thick
    return (X,Y,Z)
rows=[[tagpt(p) for p in P],[tagpt(p) for p in inr],
      [tagpt(p,.0023) for p in inr],[tagpt(p,.0023) for p in P]]
idx=[[v(p) for p in row] for row in rows]
for j,k in enumerate([5,7,5,7]):
    q=(j+1)%len(rows)
    for i in range(len(P)):
        n=(i+1)%len(P);face((idx[j][i],idx[j][n],idx[q][n],idx[q][i]),k)
hx,hy,hz=tagpt(hole)
swept([(.009,-.014,.193),(.024,-.059,.184),(.039,-.108,.163),(.051,-.150,.156),(.060,-.173,.131),(.065,-.182,.102),(hx,hy-.004,hz+.003),
       (hx+.006,hy-.004,hz),(hx+.003,hy+.005,hz-.005)],.0028,6,8)
# Join all surfaces into one material/renderer. Planar project paper and low relief details.
mesh=bpy.data.meshes.new('HappyBirthday');mesh.from_pydata(V,[],F);mesh.update()
obj=bpy.data.objects.new('HappyBirthday',mesh);bpy.context.collection.objects.link(obj)
m=bpy.data.materials.new('FPR_Birthday');mesh.materials.append(m)
uv=mesh.uv_layers.new(name='SurfaceAtlas')
for p,k,raw in zip(mesh.polygons,K,UV):
    n=p.normal;mode=2 if abs(n.z)>.66 else 0 if abs(n.x)>abs(n.y) else 1
    for i,loop in enumerate(p.loop_indices):
        point=mesh.vertices[mesh.loops[loop].vertex_index].co
        if raw is not None:s,t=raw[i];s=.035+.93*s;t=.035+.93*t
        else:
            a,b=((point.x,point.y) if mode==2 else (point.y,point.z) if mode==0 else (point.x,point.z))
            s=.5+a/.46;t=.5+b/.51
        uv.data[loop].uv=((k%2+max(.035,min(.965,s)))/2,(k//2+max(.035,min(.965,t)))/4)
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
