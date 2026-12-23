"""FAMILY PORTRAIT / original shaped cloth school satchel. Blender 4.3: blender -b -P make_satchel.py
Static pickup mesh; dimensions in metres. Front faces -Y in Blender (+Z Unity), Z-up.
Single draw material, UV'd to SatchelCloth/SatchelSurface; run make_skin.py to remake these.
"""
from pathlib import Path
from math import *
import bpy,bmesh
from mathutils import Vector,Matrix
from mathutils.geometry import interpolate_bezier
OUT=Path(__file__).resolve().parents[3]/'Assets/_Game/Resources/RewardModels/old_backpack'
OUT.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
vertices=[];faces=[];kinds=[]
def addv(v):
    vertices.append(tuple(v));return len(vertices)-1
def face(a,t):
    faces.append(tuple(a)); kinds.append(t)
def lattice(rows,t,wrap=False,caps=False):
    ind=[[addv(p) for p in row] for row in rows]; n=len(ind[0])
    for j in range(len(ind)-1):
        for i in range(n if wrap else n-1):
            q=(i+1)%n; face([ind[j][i],ind[j][q],ind[j+1][q],ind[j+1][i]],t[j] if isinstance(t,list) else t)
    if caps:
        for j in [0,-1]:
            row=ind[j];center=addv(sum((Vector(vertices[k]) for k in row),Vector((0,0,0)))/len(row))
            for i,k in enumerate(row):face([k,row[(i+1)%n],center],t[0 if j==0 else -1] if isinstance(t,list) else t)
def sweep(points,r,t,n=6,loop=False):
    p=[Vector(x) for x in points]; rings=[];initial=None
    for i,c in enumerate(p):
        direction=(p[(i+1)%len(p)] if loop else p[min(i+1,len(p)-1)])-(p[(i-1)%len(p)] if loop else p[max(0,i-1)])
        d=direction.normalized()
        if initial is None:initial=d.orthogonal().normalized()
        initial=(initial-initial.dot(d)*d).normalized()
        if initial.length<.5:initial=d.orthogonal().normalized()
        b=d.cross(initial)
        rings.append([c+r*(cos(2*pi*j/n)*initial+sin(2*pi*j/n)*b) for j in range(n)])
    if loop:rings.append(rings[0])
    lattice(rings,t,True,not loop)
def panel(rows,t,side,offset):
    # Closed, hand-tailored piece with a contrasting visible cut/bound edge.
    grid=[[addv(p) for p in row] for row in rows]; n=len(grid[0]); m=len(rows)
    bottom=[[addv(Vector(p)+Vector(offset)) for p in row] for row in rows]
    for layer in (grid,bottom):
        for j in range(m-1):
            for i in range(n-1):face([layer[j][i],layer[j][i+1],layer[j+1][i+1],layer[j+1][i]],t)
    edges=[*[(0,i) for i in range(n)],*[(j,n-1) for j in range(1,m)],*[(m-1,i) for i in range(n-2,-1,-1)],*[(j,0) for j in range(m-2,0,-1)]]
    for (j,i),(k,h) in zip(edges,edges[1:]+edges[:1]):face([grid[j][i],grid[k][h],bottom[k][h],bottom[j][i]],side)
def profile(points,t):
    v=max(0,min(t,len(points)-1));i=min(len(points)-2,int(v));u=v-i
    p0,p1,p2,p3=[Vector(points[max(0,min(len(points)-1,k))]) for k in [i-1,i,i+1,i+2]]
    return ((2*p1)+(-p0+p2)*u+(2*p0-5*p1+4*p2-p3)*u*u+(-p0+3*p1-3*p2+p3)*u*u*u)*.5
def ribbon(points,width,thick,t=4,edge=3,roll=0):
    pp=[profile(points,i/2) for i in range(2*(len(points)-1)+1)]; rows=[]
    for i,p in enumerate(pp):
        tng=(pp[min(i+1,len(pp)-1)]-pp[max(i-1,0)]).normalized()
        u=Vector((1,0,0));u=(u-u.dot(tng)*tng).normalized()
        n=tng.cross(u).normalized()
        if roll:
            ang=roll*sin(pi*i/(len(pp)-1));u=u*cos(ang)+n*sin(ang);n=tng.cross(u)
        w=width*(.88+.12*sin(pi*i/(len(pp)-1)))
        if i==len(pp)-1:w*=.68
        rows.append([p+w*.5*u + n*thick*.28,p+w*.48*u+n*thick*.55,p-w*.48*u+n*thick*.55,p-w*.5*u+n*thick*.28,p-w*.5*u-n*thick*.28,p-w*.48*u-n*thick*.55,p+w*.48*u-n*thick*.55,p+w*.5*u-n*thick*.28])
    lattice(rows,t,True,True)
def sp(v,k):return copysign(abs(v)**k,v)
# Packed canvas body has mass in its lower outside corners; stiff rolled seams restrain
# three diagonally dragged folds. Gusset silhouette is not a bevelled extruded box.
sections=[(-.248,.180,.102,0),(-.239,.216,.125,-.006),(-.207,.243,.139,-.008),(-.145,.255,.145,-.009),(-.08,.249,.144,-.005),(-.014,.254,.142,-.001),(.055,.242,.139,.002),(.115,.230,.135,.006),(.172,.207,.119,.012),(.200,.172,.092,.017),(.204,.143,.071,.018)]
def bodyPoint(k,a):
    z,w,d,cy=sections[k];f=k/(len(sections)-1);s,c=sin(a),cos(a)
    # Shoulder under the draped lid: don't let the top corners pierce the outer panel.
    taper=max(0,(f-.46)/.54);w-=.034*taper;z-=.038*taper;d*=.90-.03*taper
    h=max(0,sin(pi*f))**.35; folding=h*(.005*sin(4*a+11*f)+.0065*cos(6*a-13*f)+.003*cos(9*a+9*f))
    corner=abs(c*s)*2
    x=sp(c,.67)*(w+folding*corner)-.016*f+.004*sin(a+7*f)*h
    y=cy+sp(s,.68)*(d+.74*folding)+.005*sin(5*a+8*f)*h
    z+=h*(.010*cos(2*a+.4)+.007*sin(4*a-4*f))+.011*f*c
    return Vector((x,y,z))
N=44
body=[[bodyPoint(k,2*pi*i/N) for i in range(N)] for k in range(len(sections))]
lattice(body,[4,4,0,0,0,0,0,0,0,2],True,True)
sweep([bodyPoint(2,2*pi*i/N) for i in range(N)],.0032,3,7,True)
# Side-gusset bias tapes follow the body tension rather than floating off its sides.
for flip in (0,1):
    for a in ((-.58,.54) if flip==0 else (pi+.66,pi-.54)):
        p=[bodyPoint(k,a) for k in range(2,10)]
        sweep(p,.0035,3,7)
# Flap passes continuously OVER the pack, with a tucked rear edge and scalloped front drop.
# Each flap side curls towards the body; press lines emanate from its two straps.
cross=[(.083,.186,.153),(.068,.211,.183),(.030,.225,.196),(-.017,.226,.208),(-.060,.215,.220),(-.100,.193,.227),(-.124,.164,.232),(-.139,.135,.231),(-.148,.091,.224),(-.153,.055,.217),(-.159,.022,.202)]
def lid(u,v):
    y,z,w=profile(cross,v*(len(cross)-1));front=max(0,(v-.48)/.52);crown=sin(pi*v);edge=abs(u)**3
    x=w*u-.016*(1-v)+.003*sin(4*v+u)
    y+=front*(.048*edge-.012*(1-u*u))+.005*sin(5*u+7*v)*crown
    z-= (.035+.021*v)*edge
    z+= .006*u+.005*sin(5*u+5*v)*crown
    z+=front*front*(-.023*(1-u*u)+.013*u+.008*sin(6*u))
    # Broad cloth compression around the straps, visible in highlights from above.
    df=exp(-((u+.49)/.116)**2)+.70*exp(-((u-.48)/.14)**2)
    # Two broad diagonal bias folds roll the flap; side curls descend into the gussets.
    wrinkle=sin(8*u-7*v+1.6)*sin(pi*v)*(.20+.80*abs(u))
    return Vector((x,y+.0085*df*front+.007*wrinkle*front,z-.0122*df*crown+.010*wrinkle*crown))
panel([[lid(-1+2*i/22,j/14) for i in range(23)] for j in range(15)],1,3,(0,.004,-.006))
for sign in (-1,1):
    sweep([lid(sign*.982,i/32) for i in range(33)],.0031,2,7)
sweep([lid(-1+2*i/40,1) for i in range(41)],.0045,3,8)
# Bellows pocket: asymmetrical corners, bulged centre and soft valleys rather than a slab.
def pocket(u,v):
    x=.001+.204*u*(.85+.15*sin(pi*v)**.75)+.007*sin(pi*v)*u*u+.004*v
    z=-.206+.168*v+.012*u+.017*abs(u)**4*(1-2*v)+.004*sin(3*u+v)
    y=-.123-.055*(1-abs(u)**2.1)*(.64+.36*sin(pi*v)**.7)-.022*sin(pi*v)**.75
    y-=.011+.008*abs(u)**2; y+=.013*abs(u)**4+.008*sin(u*6+5*v)*sin(pi*v)**2+.006*exp(-((u+.57+v*.1)/.13)**2)
    return Vector((x,y,z))
panel([[pocket(-1+2*i/18,j/8) for i in range(19)] for j in range(9)],0,2,(0,.017,0))
for s in (-1,1):sweep([pocket(s,j/18) for j in range(19)],.0037,2,7)
sweep([pocket(-1+2*i/32,1) for i in range(33)],.0053,2,7)
sweep([pocket(-1+2*i/32,0) for i in range(33)],.0035,2,7)
# Darned reddish elbow-cloth patch. Follows the pocket; a few visible bars of actual thread.
def patch(u,v):
    q=pocket(.44+.30*u+.028*(v-.5),.40+.25*(2*v-1)+.09*u)
    return q+Vector((0,-.004,0))
panel([[patch(-1+2*i/8,j/4) for i in range(9)] for j in range(5)],5,5,(0,.003,0))
for side in [0,1]:
    for j in range(7):
        a,b=[patch(-.85+1.7*(j+f)/7,.07 if side==0 else .93) for f in (0,.54)]
        sweep([a+Vector((0,-.0018,0)),b+Vector((0,-.0018,.0006))],.00145,7,5)
# Independent leather lash tabs go under antique brass loops; all openings are negative space.
for side in [-1,1]:
    s=side*.51+(.025 if side==1 else 0); pts=[]
    for j in range(13):
        v=.15+j*.85/12;p=lid(s+.025*sin(4*v+side),v);p.y-=.006*v;p.z+=.006*(1-v)+.002
        pts.append(p)
    c=pts[-1]; pts.extend([Vector((c.x+.001,c.y-.007,c.z-.015)),Vector((c.x+.004,c.y-.006,c.z-.034)),Vector((c.x+.009*side,c.y-.004,c.z-.063))])
    ribbon(pts,.043,.0055,4)
    # Double blind stitch down the two stress lines of each front strap; made of
    # dark waxed flax, not modern contrasting machine embroidery.
    def strapPos(t,sideX):
        at=profile(pts,t); direction=(profile(pts,min(len(pts)-1,t+.02))-profile(pts,max(0,t-.02))).normalized()
        u=Vector((1,0,0));u=(u-u.dot(direction)*direction).normalized()
        return at+u*sideX+direction.cross(u)*.0032
    for lr in (-1,1):
        for j in range(13):
            u=.45+j*.89
            sweep([strapPos(u,.014*lr),strapPos(u+.31,.014*lr)],.00125,7,5)
    # Blind snap/adjustment hole at the dangling tip, dark shadow bounded by rolled fibre.
    tc=strapPos(len(pts)-1.5,0)
    ring=[(tc.x+.0036*cos(2*pi*j/12),tc.y-.0008,tc.z+.0038*sin(2*pi*j/12)) for j in range(12)]
    lattice([[(tc.x+(x-tc.x)*.97,y+.0003,tc.z+(z-tc.z)*.97) for x,y,z in ring],ring],3,True,True)
    ctr=pts[-5];x=ctr.x;y=ctr.y-.014;z=ctr.z-.010;ww=.031;hh=.023;r=.006
    # Rounded rectangular open frame and separate tongue.
    path=[]
    for cx,cz,start in [(ww-r,hh-r,0),(-ww+r,hh-r,90),(-ww+r,-hh+r,180),(ww-r,-hh+r,270)]:
        for j in range(5):
            phi=radians(start+90*j/4); path.append((x+cx+r*cos(phi),y+.24*(cz+r*sin(phi)),z+cz+r*sin(phi)))
    sweep(path,.0048,6,8,True)
    sweep([(x-.002,y-.002,z-hh),(x,y-.006,z),(x+.002,y+.002,z+hh+.003)],.0032,6,6)
# Rear shoulder straps fold under their own weight, separate from the body at mid span.
for s in (-1,1):
    ribbon([(s*.114,.092,.174),(s*.143,.138,.145),(s*.190,.168,.06),(s*.217,.175,-.018),(s*.213,.167,-.09),(s*.194,.148,-.147),(s*.161,.123,-.183),(s*.178,.109,-.213)],.048,.010,3,roll=s*.28)
# Arched top handle. Width is along Y (not X) to create a thin rectangular webbing loop.
# Swept, flattened cross-section with a turn at each attachment.
p=[(-.096,.050,.199),(-.092,.047,.236),(-.074,.042,.267),(-.033,.035,.281),(.031,.029,.283),(.075,.033,.264),(.091,.041,.232),(.093,.048,.207)]
pp=[profile(p,j/3) for j in range((len(p)-1)*3+1)];rings=[]
for i,q in enumerate(pp):
    tangent=(pp[min(len(pp)-1,i+1)]-pp[max(0,i-1)]).normalized();wide=Vector((0,1,0));wide=(wide-wide.dot(tangent)*tangent).normalized()
    n=tangent.cross(wide);h=.014
    rings.append([q+wide*w+n*z for w,z in [(-h,.0038),(h,.0038),(h+.0015,0),(h,-.0038),(-h,-.0038),(-h-.0015,0)]])
lattice(rings,4,True,True)
mesh=bpy.data.meshes.new('OldBackpack');mesh.from_pydata(vertices,[],faces);mesh.update()
obj=bpy.data.objects.new('OldBackpack',mesh);bpy.context.collection.objects.link(obj)
uv=mesh.uv_layers.new(name='SurfaceAtlas');mat=bpy.data.materials.new('FPR_Satchel');mesh.materials.append(mat)
for poly,k in zip(mesh.polygons,kinds):
    n=poly.normal;mode=2 if abs(n.z)>.65 else 0 if abs(n.x)>abs(n.y) else 1
    for i in poly.loop_indices:
        p=mesh.vertices[mesh.loops[i].vertex_index].co
        a,b=((p.x,p.y) if mode==2 else (p.y,p.z) if mode==0 else (p.x,p.z))
        u=.5+a/.66;v=.49+b/.70
        uv.data[i].uv=((k%2+.035+.93*u)/2,(k//2+.05+.90*v)/4)
    poly.use_smooth=True
bm=bmesh.new();bm.from_mesh(mesh)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
for e in bm.edges:
    if e.is_manifold and e.calc_face_angle(0)>1.05:e.smooth=False
bm.to_mesh(mesh);bm.free()
# Rest tilted back slightly; the flap as well as the hand-loop reads from the overhead camera.
mesh.transform(Matrix.Rotation(radians(-16),4,'X') @ Matrix.Diagonal((1.045,1.0,1.0,1)))
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},
  use_mesh_modifiers=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',
  bake_space_transform=True,mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
