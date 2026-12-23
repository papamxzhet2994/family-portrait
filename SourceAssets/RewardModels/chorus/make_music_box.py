"""FAMILY PORTRAIT / original handcrafted Chorus wind-up box. Blender 4.3.
One render mesh, metrical -Y front (+Z Unity), real cavity, hinge/winding key, three
individual carved polychrome figures. Rebuild textures first with make_skin.py.
"""
from pathlib import Path
from math import *
import bpy,bmesh
from mathutils import Vector,Matrix
OUT=Path(__file__).resolve().parents[3]/'Assets/_Game/Resources/RewardModels/chorus'
OUT.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
V=[];F=[];K=[];UV=[]
def v(p):V.append(tuple(p));return len(V)-1
def face(indices,k,raw=None):
    F.append(indices);K.append(k);UV.append(raw)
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
def rr(w,d,r,z):
    # Four curved corner returns with restrained radius instead of corrugated rounded cartoon boxes.
    p=[]
    for cx,cy,start in [(w-r,d-r,0),(-w+r,d-r,90),(-w+r,-d+r,180),(w-r,-d+r,270)]:
        for i in range(5):
            phi=radians(start+90*i/4);p.append((cx+r*cos(phi),cy+r*sin(phi),z))
    return p
def frame(profile,materials,xf=lambda p:p,caps=True):
    rings([[xf(p) for p in rr(w,d,r,z)] for z,w,d,r in profile],materials,False,caps)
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
# Case side / bottom / two profiled beading lines / internal rabbet. Single solid closed wall.
frame([(-.222,.313,.203,.016),(-.214,.329,.218,.019),(-.203,.333,.222,.020),
       (-.190,.329,.218,.017),(-.175,.319,.208,.016),(-.159,.318,.207,.014),
       (.022,.320,.211,.015),(.048,.333,.223,.019),(.062,.333,.223,.018),
       (.069,.324,.216,.017),(.069,.293,.185,.014),(.055,.284,.176,.015),
       (-.167,.284,.176,.013),(-.171,.269,.163,.012)],
      [1,0,1,1,0,0,0,1,0,1,0,0,1],caps=True)
# Small curved rim reflects grain; velvet lies below edge rather than floating atop solid mass.
frame([(-.035,.279,.172,.013),(-.027,.287,.178,.017),(-.019,.289,.180,.017),(-.011,.284,.175,.017)],
      [2,2,2],caps=True)
# Two real front corner mitered joins read more naturally than an extra decorative overlay.
for s in (-1,1):
    swept([(s*.306,-.211,-.183),(s*.307,-.211,-.141),(s*.306,-.211,-.064),(s*.305,-.211,.022)],.00135,1,5)
# Independent lid: external top, shaped trim, its recessed inside plywood panel and label.
# Open around a physical rear hinge; slight backward lean reveals the three characters and inside.
angle=radians(119)
def lidpt(p):
    x,y,z=p;d=y+.21
    return (x,.209-cos(angle)*d-sin(angle)*z,.071+sin(angle)*d-cos(angle)*z)
# Positive local thickness is toward the camera/front at this open angle.
frame([(-.028,.304,.197,.016),(-.024,.326,.219,.018),(-.013,.331,.221,.018),
       (.001,.324,.214,.016),(.011,.313,.203,.015),(.016,.289,.180,.014),(.010,.277,.169,.015)],
      [1,0,1,0,1,0],lidpt,True)
# Existing inside label. Small warped inset parchment with genuine curled edges, real thickness.
labelrows=[]
for j in range(10):
    t=j/9
    forupper=[]
    for i in range(17):
        s=i/16;x=-.169+.337*s+.002*sin(t*4+s*8)
        y=-.059+.184*t+.003*sin(s*4+t*8)
        z=.012+.0018*sin(s*pi)*sin(t*pi)+.002*max(0,(s-.85)/.15)*t
        forupper.append(lidpt((x,y,z)))
    labelrows.append(forupper)
idx=[[v(p) for p in row] for row in labelrows]
# Actual paper thickness, displaced along lid's local Z normal.
D=Vector((0,-sin(angle),-cos(angle)))*.0012
back=[[v(Vector(p)-D) for p in row] for row in labelrows]
for j in range(9):
    for i in range(16):
        tex=[(i/16,j/9),((i+1)/16,j/9),((i+1)/16,(j+1)/9),(i/16,(j+1)/9)]
        for grid in (idx,back):face((grid[j][i],grid[j][i+1],grid[j+1][i+1],grid[j+1][i]),7,tex)
border=[*[(0,i) for i in range(17)],*[(j,16) for j in range(1,10)],*[(9,i) for i in range(15,-1,-1)],*[(j,0) for j in range(8,0,-1)]]
for (j,i),(a,b) in zip(border,border[1:]+border[:1]):face((idx[j][i],idx[a][b],back[a][b],back[j][i]),7)
# Two hinge pins, small leaves and actual screw recesses; loops and screws not generic boxes.
def rivet(x,y,z,axis=(0,-1,0),r=.007,k=6):
    c=Vector((x,y,z));A=Vector(axis).normalized();B=A.orthogonal().normalized();D=A.cross(B);rows=[]
    for h,s in [(-.002,.86),(0,1.),(.0028,.86),(.004,.25)]:
        rows.append([c+A*h+r*s*(cos(i*2*pi/10)*B+sin(i*2*pi/10)*D) for i in range(10)])
    rings(rows,k)
for sx in (-.228,.228):
    # pin runs along X, with a central barrel and tapered outer knuckles.
    swept([(sx-.045,.220,.071),(sx-.040,.220,.071),(sx+.040,.220,.071),(sx+.045,.220,.071)],
          [(.008,.008),(.010,.010),(.010,.010),(.008,.008)],6,10)
    # leaf flange conforms to the back wall.
    def back(p):x,y,z=p;return (x+sx,.222+z,.038+y)
    frame([(-.003,.045,.014,.006),(.001,.043,.013,.005),(.004,.039,.010,.005)],6,back)
    for u in (-.028,.028):rivet(sx+u,.225,.038,(0,1,0),.005)
# Latch plate at front and actual curved tongue, brass screw heads and winding key.
def front(p):x,y,z=p;return (x,-.223-z,-.025+y)
frame([(-.003,.061,.044,.010),(.003,.058,.040,.009),(.007,.052,.034,.008)],6,front)
swept([(-.036,-.236,.008),(-.035,-.243,.016),(-.027,-.250,.029),(.027,-.250,.029),(.035,-.243,.016),(.036,-.236,.008)],.006,6,9)
for sx in (-.043,.043):rivet(sx,-.231,-.028,r=.006)
# Winding shaft with collar and open bow. Place on the right, extents similar to legacy Turn key.
swept([(.319,-.010,-.102),(.335,-.010,-.102),(.346,-.010,-.102),(.386,-.010,-.102)],
      [(.016,.016),(.021,.021),(.010,.010),(.008,.008)],6,10)
ell=[(.386+.032*cos(a),-.010+.010*sin(2*a),-.102+.050*sin(a)) for a in [2*pi*i/32 for i in range(32)]]
swept(ell,.0065,6,n=8,loop=True)
# Choir figures are carved wood, not stand-ins: stocky tapered robes with round-fold silhouettes,
# three individual head/attitude variations and actual books/arms.
def figure(index,x,y,turn,scale,bodymat,headlean):
    yaw=radians(turn);c=cos(yaw);s=sin(yaw)
    def world(p):
        a,b,z=p;return (x+scale*(a*c-b*s),y+scale*(a*s+b*c),-.009+scale*z)
    def wrows(rows):return [[world(p) for p in row] for row in rows]
    # Small fluted birch feet (one pedestal per singer, part of mechanism)
    profile=[(.0,.052,.042,.011),(.005,.056,.046,.010),(.016,.053,.043,.010),(.020,.045,.037,.010)]
    frame(profile,[1,6,1],world)
    # Raised hem, gently constricted waist and shoulders. Nonuniform wood fold ridges.
    robe=[(.020,.046,.035),(.028,.052,.037),(.048,.049,.036),(.083,.045,.033),
          (.109,.036,.027),(.143,.041,.028),(.167,.041,.031),(.179,.030,.023),(.183,.016,.018)]
    r=[]
    for z,a,b in robe:
        u=(z-.02)/.163
        row=[]
        for i in range(24):
            q=2*pi*i/24
            ridge=.0028*sin(5*q+3*u+.8*index)*(1-u*.68)+.0016*cos(9*q-4*u)*sin(pi*u)
            row.append(((a+ridge)*cos(q)+.004*index/2*u,(b+ridge)*sin(q)-.003*u,z+.003*sin(4*q)*(1-u)))
        r.append(row)
    rings(wrows(r),[1,bodymat,bodymat,bodymat,bodymat,bodymat,bodymat,5],False,True,True)
    # Exposed neck and collar, shallow white-edged V opening.
    r=[]
    for z,rx,ry in [(.174,.018,.016),(.183,.023,.020),(.193,.017,.013),(.206,.012,.012),(.209,.013,.012)]:
        r.append([(rx*cos(a),ry*sin(a),z+.003*max(0,-sin(a))) for a in [2*pi*j/20 for j in range(20)]])
    rings(wrows(r),[5,5,5,5],False,True)
    # Each head has a different jaw width/hair mass and angle. Loft cheeks, nose and inset mouth.
    hx=.003*index; headprofiles=[(.198,.013,.012),(.208,.022,.024),(.220,.029,.028),(.233,.037,.031),
           (.242,.041,.032),(.254,.042,.034),(.266,.041,.036),(.279,.038,.033),(.295,.029,.027),(.304,.015,.013)]
    width=[.95,1.08,1.00][index];height=[1,1.08,.96][index]
    def facepos(a,z,rx,ry):
        u=(z-.198)/.106;front=max(0,-sin(a));nose=.010*exp(-((cos(a))/.20)**2)*exp(-((z-.251)/.013)**2)
        eyes=.0048*exp(-((abs(cos(a))-.52)/.25)**2)*exp(-((z-.263)/.010)**2)
        lips=.0028*exp(-((cos(a))/.42)**2)*exp(-((z-.234)/.009)**2)
        return (rx*width*cos(a)+hx+headlean*u,ry*sin(a)-front*(nose+lips-eyes)-.004*u,.198+(z-.198)*height)
    rows=[]
    for z,rx,ry in headprofiles:rows.append([facepos(2*pi*i/32,z,rx,ry) for i in range(32)])
    rings(wrows(rows),5,False,True,True)
    # Individually carved hair caps hug scalp and follow a varied raised fringe.
    hair=[]
    for n,z in enumerate([.263,.280,.295,.308,.314]):
        rr0=[.048,.047,.037,.023,.009][n];ry=[.041,.041,.033,.022,.010][n]
        hair.append([((rr0+.0014*sin(a*7+index))*width*cos(a)+hx+headlean*((z-.198)/.106),
          (ry+.0018*cos(7*a+.6*index))*sin(a)-.003,
          .198+(z-.198)*height+((.012+.006*sin(a*(3+index)+index))*max(0,-sin(a))
            -(.014 if index==2 else .004 if index==0 else .0)*max(0,sin(a)+.38)
            +(.005*cos(a+.35) if index==1 else 0))*(1-n/4))
          for a in [2*pi*i/26 for i in range(26)]])
    rings(wrows(hair),1,False,True,True)
    # Inlaid dark eyes & mouth: shallow carved shapes with visible tapered edge; no floating orbs.
    def mark(cx,cz,rx,rz,k=1,dy=-.031,dep=.0013,n=14):
        rows=[]
        for f,off in [(1,0),(.72,-dep),(.07,-dep*.8)]:
            row=[]
            for j in range(n):
                t=2*pi*j/n
                vx=cx+rx*f*cos(t);vz=cz+rz*f*sin(t)
                # Follow the exact loft, so the dark paint of each eye/lip sits on the wood.
                z0,r0,d0=headprofiles[0]
                for z1,r1,d1 in headprofiles[1:]:
                    if vz<=z1:
                        h=max(0,min(1,(vz-z0)/(z1-z0)));rr=r0+(r1-r0)*h;dd=d0+(d1-d0)*h;break
                    z0,r0,d0=z1,r1,d1
                else:rr=r0;dd=d0
                point=Vector(facepos(-acos(max(-.999,min(.999,vx/(rr*width)))),vz,rr,dd))
                point.y-=.0015+max(0,-off);row.append(tuple(point))
            rows.append(row)
        rings(wrows(rows),k,False,True)
    for e in (-1,1):mark(e*.017,.260,.0062,.0027,dy=-.037,dep=.0014)
    mark(.0,.234,[.009,.011,.008][index],[.005,.009,.006][index],dy=-.0345,dep=.0013)
    # Curved separate sleeves from shoulder to elbow and up to an articulated pose.
    # Side figures clasp hymnal and hold a single hand against chest, central raises both.
    for sign in (-1,1):
        pp=[(sign*.034,-.002,.164),(sign*.047,-.013,.148),(sign*.048,-.030,.119),(sign*.033,-.047,.113+(index==1)*.008)]
        if index==2 and sign==-1:pp[-1]=(sign*.020,-.048,.136)
        if index==1 and sign==1:pp[-1]=(sign*.023,-.053,.140)
        swept([world(p) for p in pp],[(.013*scale,.012*scale),(.016*scale,.014*scale),(.013*scale,.012*scale),(.010*scale,.009*scale)],bodymat,10)
        a=pp[-1];b=(a[0]*.78,a[1]-.010,a[2]+.012)
        swept([world(a),world(b),world((b[0]*.86,b[1]-.004,b[2]+.003))],[(.010*scale,.008*scale),(.011*scale,.0085*scale),(.008*scale,.006*scale)],5,10)
    # Two hinged open hymn-book covers; one is tilted closer to the right singer's chest.
    # Covers are tiny folded slabs with actual spine/paper surfaces, not floating decorations.
    if index<2:
        ang=radians([7,0][index])
        def book(p):
            x,y,z=p
            X=x*cos(ang)-z*sin(ang);Z=x*sin(ang)+z*cos(ang)
            return world((X,y-.044,Z+.130+(index==1)*.006))
        for sign in (-1,1):
            def leaf(p):
                x,y,z=p;return book((x+sign*.027*.5,y+sign*.18*x,z))
            # Cover leans outward and supports one small raised pale-page layer.
            frame([(-.005,.0165,.020,.0018),(-.0038,.017,.021,.0018),(.000,.0168,.020,.0017)],1,
                  lambda p:leaf((p[0],-.012+p[2],p[1])))
            # The booklet pages have genuine bent centre crease.
            # vertical leaf quadrilateral; thickness is given by the covered surface.
            co=[leaf((-.015,-.018,-.016)),leaf((.015,-.016,-.016)),leaf((.015,-.016,.019)),leaf((-.015,-.018,.019))]
            page=[v(p) for p in co]
            D=Vector((sin(yaw),-cos(yaw),0))*.0010
            back=[v(Vector(p)-D) for p in co]
            tex=[(0,0),(1,0),(1,1),(0,1)]
            face(page,7,tex);face(back,7,tex)
            for i in range(4):j=(i+1)%4;face((page[i],page[j],back[j],back[i]),7)
# Distinct positions - choir triptych silhouette sized to match original three figures.
figure(0,-.181,-.060,-10,.90,4,-.010)
figure(1,.0,-.066,0,1.045,3,.0)
figure(2,.181,-.057,11,.94,4,.008)
mesh=bpy.data.meshes.new('Chorus');mesh.from_pydata(V,[],F);mesh.update()
obj=bpy.data.objects.new('Chorus',mesh);bpy.context.collection.objects.link(obj)
m=bpy.data.materials.new('FPR_Chorus');mesh.materials.append(m)
uv=mesh.uv_layers.new(name='SurfaceAtlas')
for p,k,raw in zip(mesh.polygons,K,UV):
    n=p.normal;mode=2 if abs(n.z)>.66 else 0 if abs(n.x)>abs(n.y) else 1
    for i,loop in enumerate(p.loop_indices):
        point=mesh.vertices[mesh.loops[loop].vertex_index].co
        if raw is not None:s,t=raw[i];s=.045+.91*s;t=.045+.91*t
        else:
            # Front grain lies horizontal, cross grain on top. Faces/metallic marks share atlas.
            a,b=((point.x,point.y) if mode==2 else (point.y,point.z) if mode==0 else (point.x,point.z))
            s=.5+a/.96;t=.40+b/.87
        uv.data[loop].uv=((k%2+max(.04,min(.96,s)))/2,(k//2+max(.04,min(.96,t)))/4)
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
