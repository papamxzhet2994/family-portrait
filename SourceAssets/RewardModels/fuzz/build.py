"""Build the distinctive 2-knob vintage Fuzz pedal. One mesh and material, no new pickup logic."""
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
# Sheet metal wedge: low front lip rising toward a high rear electronics cavity, with a folded bottom.
# Base and upper shell differ in width, leaving a deliberate seam just below folded side cheeks.
slab([(.406,.402,.021,-.077,0),(.422,.419,.023,-.071,0),(.429,.419,.022,-.062,0)], [3,2],(3,3))
slab([(.431,.420,.021,-.057,0),(.443,.421,.025,-.051,0),(.455,.428,.021,.011,.183),(.450,.425,.020,.023,.183),(.437,.412,.018,.028,.183)],
     [4,2,2,2],(4,0))
# Bent side cheeks wrap the low face lip and the high back edge. Their rounded hem is authentic
# folded sheet geometry, not an exaggerated block or an identical Distortion housing.
for s in [-1,1]:
    def ring(y,front):
        z=.024+y*.183
        x=s*(.216+(.002 if y<0 else 0))
        y+=front
        return [(x+s*a,y,z+b) for a,b in [(0,.001),(.008,.002),(.012,-.003),(.014,-.008),(.014,-.061),(.010,-.068),(-.005,-.073),(-.007,-.066),(.006,-.060),(.006,-.010),(.002,-.006),(0,-.005)]]
    loft([ring(y,0) for y in [-.203,-.199,-.18,.18,.199,.204]], [2,2,2,2,2],(3,3))
# Wide brushed alloy control plate inset into sloped face.
slab([(.372,.180,.014,.028+.100*.183+.0005,.183),(.377,.181,.015,.028+.100*.183+.0045,.183),
      (.371,.177,.012,.028+.100*.183+.0074,.183)], [3,3],(None,1),y=.100)
for x,at in [(-.118,141),(.118,38)]:
    y=.108;z=.036+y*.183
    # Raised skirt and large fluted 'radio' dials, larger than Distortion's three-knob row.
    revol(x,y,z,[(.061,0,0),(.063,.004,0),(.062,.009,0),(.057,.013,0)],[3,3,1],(None,3))
    revol(x,y,z,[(.056,.011,0),(.063,.018,.0015),(.063,.021,.003),(.058,.052,.003),(.054,.057,.0015),(.048,.059,0)],
          [4,4,4,4,4],(None,4),segments=64,lobes=16)
    an=math.radians(at)
    def ptr(c,dy):
        return [(x+cos(an)*(u+c)-sin(an)*v,y+sin(an)*(u+c)+cos(an)*v,z+.0593+dy) for u,v in [(-.014,-.003),(.014,-.003),(.014,.003),(-.014,.003)]]
    loft([ptr(.032,0),ptr(.032,.0012)],[5],(None,5))
# Lower center stomp switch: scuffed steel/plated collar, threaded neck and rounded pusher.
x=.015;y=-.132;z=.028+y*.183
revol(x,y,z,[(.043,0,0),(.046,.004,0),(.046,.011,0),(.042,.014,0)],[3,3,1],(None,1),segments=32)
revol(x,y,z,[(.033,.013,0),(.036,.017,0),(.036,.025,0),(.031,.029,0)],[3,1,3],(None,3),segments=6,angle=.31)
revol(x,y,z,[(.017,.027,0),(.017,.042,0),(.025,.046,0),(.026,.054,0),(.023,.059,0),(.018,.060,0)],
      [3,3,3,3,3],(None,3))
# The original blown amber diode stays as a small smoked, non-emissive lens.
x=.157;y=-.113;z=.029+y*.183
revol(x,y,z,[(.013,0,0),(.013,.003,0),(.010,.004,0),(.0095,.008,0),(.006,.011,0)], [3,4,9,9],(None,9),20)
# Face assembly screws visibly sunk in each corner; no glows.
for x in [-.193,.193]:
    for y in [-.182,.184]:
        z=.028+y*.183
        revol(x,y,z,[(.010,0,0),(.010,.0018,0),(.0078,.0039,0)],[1,3],(None,3),18)
        pts=[(x+u,y+v,z+.004) for u,v in [(-.005,-.0012),(.005,-.0012),(.005,.0012),(-.005,.0012)]];a=len(vs);vs.extend(pts);face(range(a,a+4),4)
# Main jack + battered right-angle connector. The torn cable curls around the edge instead of floating straight out.
# The intact socket and the crushed plug both read as one assembled connection.
x=.216;y=.034;z=-.013
revol(x,y,z,[(.032,0,0),(.035,.008,0),(.035,.014,0)], [3,1],(None,3),24,axis=1)
revol(x,y,z,[(.028,.013,0),(.032,.019,0),(.032,.026,0),(.028,.028,0)],[3,3,3],(None,3),6,.22,axis=1)
revol(x,y,z,[(.021,.028,0),(.022,.035,0),(.023,.044,0),(.024,.051,0),(.021,.055,0)],
      [3,3,3,3],(None,3),24,axis=1)
def tube(points,radii,k,N=20):
    rings=[]
    for j,(p,r) in enumerate(zip(points,radii)):
        p=Vector(p);t=(Vector(points[min(j+1,len(points)-1)])-Vector(points[max(j-1,0)])).normalized()
        u=t.cross(Vector((0,0,1))).normalized();v=t.cross(u)
        rings.append([p+r*(cos(i*2*pi/N)*u+sin(i*2*pi/N)*v) for i in range(N)])
    loft(rings,[k]*(len(rings)-1),(None,k))
tube([(.262,.034,-.013),(.274,.034,-.013),(.290,.029,-.011),(.299,.017,-.009),(.301,.003,-.007),(.298,-.012,-.007)], [.020,.024,.024,.022,.021,.018],6)
tube([(.298,-.012,-.007),(.298,-.024,-.007),(.295,-.032,-.006),(.291,-.042,-.006)], [.016,.015,.014,.010],7)
tube([(.291,-.042,-.006),(.282,-.064,-.005),(.276,-.089,-.002),(.277,-.116,.005),(.285,-.142,.013),(.299,-.159,.022),(.312,-.157,.034),(.318,-.147,.041)],
     [.010,.010,.0095,.0095,.0095,.010,.0095,.009],7)
# Short pale copper strands at the physically torn tip; not decorative wires crossing the pedal.
for dx,dz in [(-.004,0),(.002,.003),(.003,-.004)]:
    tube([(.318+dx,-.147,.041+dz),(.320+dx,-.137,.045+dz),(.322+dx,-.133,.048+dz)], [.0017,.0015,.0013],9,8)
# Opposite empty instrument input has a real dark circular recess.
x=-.218;y=.030;z=-.012
revol(x,y,z,[(.031,0,0),(.035,.009,0),(.035,.014,0),(.027,.017,0),(.026,.023,0),(.014,.024,0),(.013,.012,0)],
      [3,3,3,1,3,4],(None,4),24,axis=-1)
mesh=bpy.data.meshes.new('WedgePedal');mesh.from_pydata(vs,[],fs);mesh.update()
obj=bpy.data.objects.new('Fuzz',mesh);bpy.context.collection.objects.link(obj)
tiles=[(4,4,508,508),(516,4,1020,508),(4,516,252,764),(260,516,508,764),(516,516,764,764),(772,516,1020,764),(4,772,252,1020),(260,772,508,1020),(516,772,764,1020),(772,772,1020,1020)]
uv=mesh.uv_layers.new(name='EnamelAtlas')
for f,k in zip(mesh.polygons,groups):
    l,t,r,b=tiles[k]
    for j in f.loop_indices:
        p=mesh.vertices[mesh.loops[j].vertex_index].co
        if k==0:a,c=p.x/.418+.5,p.y/.408+.5
        elif k==1 and p.y>.005 and abs(p.z-(.036+p.y*.183))<.012:a,c=p.x/.376+.5,(p.y-.100)/.176+.5
        elif abs(f.normal.z)>.57:a,c=p.x/.46+.5,p.y/.46+.5
        elif abs(f.normal.x)>abs(f.normal.y):a,c=p.y/.50+.5,p.z/.24+.5
        else:a,c=p.x/.50+.5,p.z/.24+.5
        uv.data[j].uv=((l+(r-l)*max(.003,min(.997,a)))/1024,1-(b-(b-t)*max(.003,min(.997,c)))/1024)
    f.use_smooth=len(f.vertices)==4 and k not in (0,1)
bm=bmesh.new();bm.from_mesh(mesh)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
for e in bm.edges:
    if e.is_manifold and e.calc_face_angle(0)>.44:e.smooth=False
bm.to_mesh(mesh);bm.free()
# 54° rotation leaves all large features intelligible from elevated game camera; balance silhouette about pickup pivot.
mesh.transform(Matrix.Translation((-.040,0,.005)) @ Matrix.Rotation(math.radians(54),4,'X'))
mat=bpy.data.materials.new('FPR_Fuzz');mat.diffuse_color=(.26,.17,.28,1);obj.data.materials.append(mat)
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},use_mesh_modifiers=True,
 axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
