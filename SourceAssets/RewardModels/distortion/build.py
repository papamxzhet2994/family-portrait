"""Blender 4.3: blender -b -P build.py -- path/to/distortion. Original mesh, one material/draw at pickup scale.
Construction plane XY; +Y is the control end, +Z is out of the cast enclosure. FBX front is Unity +Z.
"""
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
    for ring in rings:vs.extend(ring)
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
# The rear casting grows in plan from bottom to lip. A separate reveal emphasizes the enclosure seam.
slab([(.413,.604,.044,-.117,.035),(.434,.628,.045,-.109,.035),(.435,.629,.045,-.100,.035)], [7,2],(7,7))
slab([(.435,.628,.041,-.098,.035),(.448,.644,.045,-.087,.035),(.481,.678,.037,.005,.075),(.483,.679,.035,.017,.075),(.469,.665,.031,.029,.075)], [4,1,1,1],(4,1))
slab([(.463,.656,.030,.030,.075),(.458,.651,.029,.032,.075)], [2],(None,0))
# Treadle shell pivots towards its narrow heel, crown and side hinge pin are visible from oblique views.
slab([(.363,.301,.027,.039,-.055),(.404,.330,.038,.054,-.070),(.412,.333,.032,.076,-.084),(.395,.320,.031,.087,-.085)],[4,7,2],(4,1),y=-.120)
slab([(.366,.280,.026,.088,-.085),(.369,.280,.025,.095,-.085),(.357,.272,.022,.103,-.085)],[4,3],(None,3),y=-.117)
for i in range(8):
    yy=-.226+i*.031; ww=.328-(abs(yy+.118)/.108)**3*.014
    zz=.103-(yy+.117)*.085
    slab([(ww,.014,.006,zz,-.085),(ww-.007,.010,.004,zz+.006,-.085)],[3],(None,3),y=yy,steps=3)
# Three ribbed bakelite knobs on plated ferrules, differing indicator angles intentionally.
for x,at in [(-.139,141),(0,77),(.139,33)]:
    y=.214;z=.032+y*.075
    revol(x,y,z,[(.054,0,0),(.055,.007,0),(.051,.011,0)], [7,2],(None,7))
    revol(x,y,z,[(.046,.009,0),(.051,.015,.0016),(.047,.050,.003),(.043,.056,.001),(.038,.060,0)],
          [4,3,3,3],(None,4),segments=48,lobes=16)
    # Ivory pointer in the rotating cap, not a floating deck marking.
    an=math.radians(at)
    def ptr(c,dy):
        return [(x+cos(an)*(u+c)-sin(an)*v,y+sin(an)*(u+c)+cos(an)*v,z+.0602+dy) for u,v in [(-.010,-.0031),(.010,-.0031),(.010,.0031),(-.010,.0031)]]
    loft([ptr(.024,0),ptr(.024,.0008)],[5],(None,5))
# Mechanical input/output sockets: cut-ring bush, real hex collar, dark inner bore, outer lip.
for s,y in [(-1,.110),(1,.108)]:
    x=s*.224;z=-.029
    revol(x,y,z,[(.034,0,0),(.037,.013,0),(.037,.019,0)], [4,7],(None,7),24,axis=s)
    revol(x,y,z,[(.040,.018,0),(.042,.021,0),(.042,.036,0),(.037,.039,0)], [2,2,2],(None,7),6,.22,axis=s)
    revol(x,y,z,[(.027,.038,0),(.026,.046,0),(.029,.049,0),(.028,.052,0),(.016,.052,0),(.014,.047,0),(.014,.036,0)],
          [7,2,2,2,7,4],(None,4),28,axis=s)
# Four seated screws with visibly cut slots as small dark recesses in their domes.
for x in [-.194,.194]:
    for y in [-.287,.297]:
        if y>0: x=x*.997
        z=.033+y*.075
        revol(x,y,z,[(.012,0,0),(.012,.002,0),(.0095,.005,0)], [7,2],(None,2),18)
        pts=[(x+u,y+v,z+.0052) for u,v in [(-.006,-.0012),(.006,-.0012),(.006,.0012),(-.006,.0012)]]
        a=len(vs); vs.extend(pts);face(range(a,a+4),4)
# Small non-emissive red lens, shielded ferrule.
revol(0,.044,.035,[(.014,0,0),(.014,.004,0),(.011,.005,0),(.010,.008,0),(.006,.011,0)],[7,2,6,6],(None,6),20)
mesh=bpy.data.meshes.new('BentCasting');mesh.from_pydata(vs,[],fs);mesh.update()
obj=bpy.data.objects.new('Distortion',mesh);bpy.context.collection.objects.link(obj)
tiles=[(4,4,508,764),(516,4,764,252),(772,4,1020,252),(516,260,764,508),(772,260,1020,508),(516,516,764,764),(772,516,1020,764),(4,772,508,1020)]
uv=mesh.uv_layers.new(name='EnamelAtlas')
for f,k in zip(mesh.polygons,groups):
    l,t,r,b=tiles[k]
    for j in f.loop_indices:
        p=mesh.vertices[mesh.loops[j].vertex_index].co
        if k==0 or abs(f.normal.z)>.57:a,c=p.x/.50+.5,p.y/.70+.5
        elif abs(f.normal.x)>abs(f.normal.y):a,c=p.y/.80+.5,p.z/.60+.5
        else:a,c=p.x/.65+.5,p.z/.60+.5
        if k==0:a,c=p.x/.48+.5,p.y/.684+.5
        uv.data[j].uv=((l+(r-l)*max(.003,min(.997,a)))/1024,1-(b-(b-t)*max(.003,min(.997,c)))/1024)
    f.use_smooth=len(f.vertices)==4 and k!=0
bm=bmesh.new();bm.from_mesh(mesh)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
for e in bm.edges:
    if e.is_manifold and e.calc_face_angle(0)>.40:e.smooth=False
bm.to_mesh(mesh);bm.free()
# 58 degree face tilt exposes all controls from the overhead camera; center cast at floating pivot.
mesh.transform(Matrix.Translation((0,0,.006)) @ Matrix.Diagonal((1,1,.968,1)) @ Matrix.Rotation(math.radians(58),4,'X'))
mat=bpy.data.materials.new('FPR_Distortion');mat.diffuse_color=(.25,.27,.31,1);obj.data.materials.append(mat)
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},use_mesh_modifiers=True,
 axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
