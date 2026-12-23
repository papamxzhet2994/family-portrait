"""Build Mute, a heavy hinged floor-rocker pedal. One mesh and material, no new pickup logic."""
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
# Cast iron wedge with a bent toe, two impact dents incorporated into the outer mesh.
# On the lower right shoulder, a hammered shape is swept through corresponding rings.
def dented_slab(spec,ks,caps,x=0,y=0):
    rings=[]
    for w,h,r,z,slope in spec:
        ring=[]
        for a,b in rounded(w,h,r,x,y,steps=12):
            u=.010*math.exp(-((a-.238)/.032)**2-((b+.190)/.045)**2)
            u+=.0055*math.exp(-((a-.28)/.024)**2-((b+.095)/.047)**2)
            a-=u*.55;b+=u*.35-.025*(max(0,-b/(h*.5)))**2
            ring.append((a,b,z+(b-y)*slope-u))
        rings.append(ring)
    loft(rings,ks,caps)
dented_slab([(.535,.402,.035,-.106,0),(.552,.418,.039,-.102,0),(.556,.420,.039,-.092,0)],[2,1],(1,1))
dented_slab([(.557,.421,.041,-.088,0),(.571,.424,.042,-.080,0),(.584,.426,.040,-.065,.070),(.578,.423,.037,-.015,.14),
             (.564,.410,.035,.002,.14),(.551,.401,.034,.006,.14)],[8,1,0,0,0],(8,0))
# Heel pivot mount left and right plus transverse circular axle. Identifiable hinges and
# the mechanical gap under the suspended rocker differentiate it from the other pedals.
for s in (-1,1):
    x=s*.208;y=.151
    slab([(.061,.083,.012,.008,0),(.067,.080,.012,.014,0),(.062,.066,.013,.043,-.055),(.049,.056,.010,.048,-.055)],
          [1,0,2],(None,2),x=x,y=y,steps=6)
# Axle has a continuous central tube and actual collars, broad visually readable end caps.
revol(-.229,.151,.044,[(.023,0,0),(.025,.003,0),(.025,.455,0),(.023,.461,0)], [2,8,2],(2,2),28,axis=1)
for s in (-1,1):
    revol(s*.226,.151,.044,[(.029,0,0),(.032,.005,0),(.032,.012,0),(.029,.015,0),(.018,.016,0)],
          [2,2,2,2],(None,2),28,axis=s)
    # A dark slot on the circular pin end.
    q=s*.2425;offset=len(vs);vs.extend([(q,.151+u,.044+v) for u,v in [(-.010,-.0017),(.010,-.0017),(.010,.0017),(-.010,.0017)]])
    face(range(offset,offset+4),3)
# Raised rocker foot base. Its toe (front) is lifted, heel seats on axis, deep skirt reads as
# substantial cast material. Top is broad and curved, not a row of isolated boxes.
treadY=.013
slab([(.449,.291,.042,.058,-.223),(.474,.310,.043,.062,-.223),(.486,.317,.046,.075,-.223),
      (.482,.310,.044,.087,-.223),(.464,.296,.040,.092,-.223)],[2,8,2,2],(8,3),y=treadY,steps=9)
slab([(.443,.278,.037,.0924,-.223),(.449,.279,.039,.096,-.223),(.440,.270,.036,.101,-.223)],[3,3],(None,3),y=treadY,steps=9)
# Rib runs have trapezoidal shoulder bevels and broken chevron ends stamped in the old foot plate.
# Slightly offset wear in each run, all seated on the underside grip's slope.
for i in range(6):
    yy=-.105+i*.047
    for s in (-1,1):
        cx=s*.109;L=.193
        rings=[]
        # Swept genuine taper and shallow kink, faint asymmetries reflect repeated pressure.
        for w,h,r,zz in [(L,.019,.008,.102),(L+.004,.020,.008,.106),(L-.007,.013,.005,.112),(L-.011,.011,.004,.114)]:
            row=[]
            for a,b in rounded(w,h,r,x=cx,y=yy,steps=4):
                dy=.012*s*(a-cx)/.10
                row.append((a,b+dy,zz-(b+dy-treadY)*.223))
            rings.append(row)
        loft(rings,[3,2,2],(None,2))
# Lower recessed dark fuse cup on the front shoulder, orange non-emissive status lens behind it.
x=-.200;y=-.194;z=.006+y*.14
slab([(.082,.047,.010,z,.14),(.089,.053,.011,z+.002,.14),(.085,.049,.008,z+.007,.14),(.061,.034,.007,z+.008,.14),
      (.055,.031,.006,z+.002,.14)],[0,9,6,6],(None,3),x=x,y=y,steps=5)
revol(x,y,z+.003,[(.015,0,0),(.016,.004,0),(.013,.006,0),(.012,.009,0),(.009,.011,0)], [3,6,7,7],(None,7),24)
# Chipped matte identification plate where original plate was located. Long axis across tread.
slab([(.208,.039,.008,z,.14),(.213,.043,.009,z+.002,.14),(.209,.039,.007,z+.0038,.14)],[8,5],(None,5),x=.048,y=-.194,steps=6)
# Bolt heads set into plate and case shoulder, with slotted recesses.
for x,y in [(-.044,-.193),(.140,-.192),(-.246,.188),(.246,.188)]:
    z=.006+y*.14+.004
    revol(x,y,z,[(.007,0,0),(.007,.0015,0),(.0058,.0027,0)],[8,2],(None,2),16)
# Black ring inside original left side jack, collar and real bore with an inward tube.
x=-.277;y=.061;z=-.032
revol(x,y,z,[(.026,0,0),(.032,.009,0),(.032,.014,0)], [3,2],(None,2),24,axis=-1)
revol(x,y,z,[(.026,.014,0),(.029,.018,0),(.029,.032,0),(.026,.036,0)],[2,2,2],(None,2),6,.22,axis=-1)
revol(x,y,z,[(.025,.036,0),(.024,.043,0),(.025,.046,0),(.023,.050,0),(.015,.050,0),(.013,.042,0),(.013,.021,0)],
      [2,2,2,2,3,3],(None,3),28,axis=-1)
mesh=bpy.data.meshes.new('RockerPedal');mesh.from_pydata(vs,[],fs);mesh.update()
obj=bpy.data.objects.new('Mute',mesh);bpy.context.collection.objects.link(obj)
tiles=[(4,4,508,508),(516,4,1020,508),(4,516,252,764),(260,516,508,764),(516,516,764,764),(772,516,1020,574),(4,772,252,1020),(260,772,508,1020),(516,772,764,1020),(772,772,1020,1020)]
uv=mesh.uv_layers.new(name='MuteAtlas')
for f,k in zip(mesh.polygons,groups):
    l,t,r,b=tiles[k]
    for j in f.loop_indices:
        p=mesh.vertices[mesh.loops[j].vertex_index].co
        if k==5:a,c=(p.x-.048)/.213+.5,(p.y+.194)/.043+.5
        elif k in (3,4):a,c=p.x/.50+.5,p.y/.45+.5
        elif abs(f.normal.z)>.57:a,c=p.x/.58+.5,p.y/.45+.5
        elif abs(f.normal.x)>abs(f.normal.y):a,c=p.y/.50+.5,p.z/.27+.5
        else:a,c=p.x/.58+.5,p.z/.27+.5
        uv.data[j].uv=((l+(r-l)*max(.003,min(.997,a)))/1024,1-(b-(b-t)*max(.003,min(.997,c)))/1024)
    f.use_smooth=len(f.vertices)==4 and k!=5
bm=bmesh.new();bm.from_mesh(mesh)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
for e in bm.edges:
    if e.is_manifold and e.calc_face_angle(0)>.44:e.smooth=False
bm.to_mesh(mesh);bm.free()
mesh.transform(Matrix.Rotation(math.radians(54),4,'X'))
mesh.calc_loop_triangles()
assert min(t.area for t in mesh.loop_triangles)>=1e-12
mat=bpy.data.materials.new('FPR_Mute');mat.diffuse_color=(.42,.19,.09,1);obj.data.materials.append(mat)
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},use_mesh_modifiers=True,
 axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
