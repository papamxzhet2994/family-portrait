"""Blender 4.3.2 authored beech dining chair, single mesh/draw; no runtime additions.
Constructed upright with front along Blender -Y (Unity +Z). Old pickup pivot and motion retained.
"""
import bpy,bmesh,sys,math,random
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(exist_ok=True,parents=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
verts=[];polys=[];uvs=[];smooth=[]
rng=random.Random(19379)
def atlas(tile,u,v):
    # 2x2 image used by paint.py, top-left pixel coordinates. Clamp into safe interior.
    return ((tile%2+(.022+.956*min(.999,max(.001,u))))*.5,1-(tile//2+(.022+.956*(1-min(.999,max(.001,v)))))*.5)
def emit(rings,tile,uvside,caps=(True,True)):
    N=len(rings[0]);j0=len(verts)
    for r in rings:verts.extend(r)
    for j in range(len(rings)-1):
        for i in range(N):
            a=j0+j*N+i;b=j0+j*N+(i+1)%N
            polys.append((a,b,b+N,a+N));uvs.append([uvside(k,l) for k,l in [(j,i),(j,i+1),(j+1,i+1),(j+1,i)]]);smooth.append(True)
    for end,on in enumerate(caps):
        if on:
            ids=list(range(N)) if end else list(reversed(range(N)))
            r=len(rings)-1 if end else 0
            center=sum((Vector(x) for x in rings[r]),Vector())/N
            rad=max((Vector(p)-center).length for p in rings[r]);u=Vector(rings[r][0])-center;u.normalize()
            v=(Vector(rings[r][N//4])-center);v=(v-u*v.dot(u)).normalized()
            polys.append([j0+r*N+k for k in ids]);uvs.append([atlas(2,.5+(Vector(rings[r][k])-center).dot(u)/rad*.45,.5+(Vector(rings[r][k])-center).dot(v)/rad*.45) for k in ids]);smooth.append(False)
def profile(w,d,r,steps=4):
    P=[]
    for cx,cy,a in [(w/2-r,d/2-r,0),(-w/2+r,d/2-r,90),(-w/2+r,-d/2+r,180),(w/2-r,-d/2+r,270)]:
        for i in range(steps+1):
            t=math.radians(a+90*i/steps);P.append((cx+r*cos(t),cy+r*sin(t)))
    return P
def timber(spec,ref,tile=0):
    # Center-line sweep, rounded rectangular cross-section. Tapering and curves follow grain.
    ref=Vector(ref);rings=[]
    for j,(p,w,d,b) in enumerate(spec):
        p=Vector(p)
        tang=Vector(spec[min(j+1,len(spec)-1)][0])-Vector(spec[max(0,j-1)][0]);tang.normalize()
        u=(ref-ref.dot(tang)*tang).normalized();v=tang.cross(u).normalized()
        rings.append([p+u*x+v*y for x,y in profile(w,d,b)])
    ofs=rng.uniform(.025,.25);span=.66;uv=lambda j,i:atlas(tile,((i/len(rings[0]))*.70+ofs),.03+.94*j/(len(rings)-1))
    emit(rings,tile,uv)
# Four bearing posts: rear leg and each outer back upright are continuous shaped timber,
# not a stack of touching primitives. Rounded foot ends and seat entry chamfers.
for s in [-1,1]:
    def p(x,y,z):return(s*x,y,z)
    timber([(p(.171,.121,-.304),.030,.029,.007),
            (p(.171,.121,-.300),.038,.036,.007),
            (p(.163,.112,-.267),.039,.042,.008),
            (p(.145,.104,-.130),.048,.042,.009),
            (p(.137,.108,-.056),.049,.045,.009),
            (p(.139,.102,-.010),.046,.044,.010),
            (p(.149,.111,.095),.042,.042,.009),
            (p(.161,.137,.200),.035,.037,.009),
            (p(.169,.146,.270),.035,.037,.007),
            (p(.168,.146,.276),.028,.030,.007)],(1,0,0))
    timber([(p(.175,-.159,-.304),.031,.030,.007),
            (p(.174,-.158,-.299),.038,.037,.008),
            (p(.156,-.149,-.190),.044,.045,.009),
            (p(.148,-.139,-.120),.051,.045,.010),
            (p(.143,-.132,-.069),.052,.048,.009),
            (p(.142,-.132,-.030),.044,.046,.008)],(1,0,0))
# Seat front and back corners are softened; the broad seat is subtly dished, front edge rounded,
# sides narrow toward back to look like a molded domestic chair, not a rectangular cube.
def seat_ring(w,d,r,z,crown):
    return [Vector((x*(1-.12*(y/d+.5)),y-.012,z+crown*(abs(x)/(.5*w))**1.5+.003*abs(y)/(.5*d))) for x,y in profile(w,d,r,12)]
seat=[seat_ring(.348,.330,.043,-.063,0),
      seat_ring(.382,.354,.047,-.053,0),
      seat_ring(.394,.366,.047,-.034,0),
      seat_ring(.387,.359,.049,-.018,.001),
      seat_ring(.370,.343,.049,-.010,.003),
      seat_ring(.322,.298,.040,-.012,.002),
      seat_ring(.175,.166,.024,-.017,.001)]
# Side UV along beveled edges, upper ring UV projected in one continuous seat chart.
n=len(seat[0]);j0=len(verts)
for ring in seat:verts.extend(ring)
for j in range(len(seat)-1):
    for i in range(n):
        a=j0+j*n+i;b=j0+j*n+(i+1)%n;ids=(a,b,b+n,a+n)
        polys.append(ids);smooth.append(True)
        uvs.append([atlas(1 if j>=2 else 0,verts[k].x/.414+.5,verts[k].y/.408+.5) for k in ids])
ids=tuple(range(j0+(len(seat)-1)*n,j0+len(seat)*n))
polys.append(ids);uvs.append([atlas(1,verts[k].x/.414+.5,verts[k].y/.408+.5) for k in ids]);smooth.append(False)
ids=tuple(reversed(range(j0,j0+n)));polys.append(ids);uvs.append([atlas(1,verts[k].x/.414+.5,verts[k].y/.408+.5) for k in ids]);smooth.append(False)
# Bent rail below seat: carved apron edges connect legs, no clutter or ornament.
for s in [-1,1]:
    y=s*.125
    spec=[((x,y,-.089+.008*(1-(abs(x)/.143)**2)),.039-.011*(1-(abs(x)/.143)**2),.026,.007) for x in [-.144,-.118,-.064,0,.064,.118,.144]]
    timber(spec,(0,0,1))
    x=s*.133
    timber([((x,y,-.087+.007*(1-(abs(y)/.125)**2)),.037-.01*(1-(abs(y)/.125)**2),.022,.006) for y in [-.130,-.09,-.045,0,.045,.09,.121]],(0,0,1))
    # Slightly bowed side low stretchers: pegs join both fore/rear legs.
    timber([((s*(.164-.004*(1-abs(y)/.14)),y,-.209+.009*(1-(abs(y)/.14)**2)),.025,.025,.007) for y in [-.146,-.09,0,.09,.118]],(0,0,1))
# Two smaller back slats and proud curved crown rail. Horizontal wood grain runs across,
# concave lumbar bow follows the sitter's spine; arched shoulders reveal chiseled silhouette.
for z0,w,th,curvature in [(.084,.045,.026,.008),(.171,.049,.028,.012),(.260,.066,.032,.018)]:
    spec=[]
    for t in [-1,-.95,-.75,-.53,-.25,0,.25,.53,.75,.95,1]:
        x=.164*t;y=.117+.10*(z0-.085)+.026*(1-t*t)
        z=z0+curvature*(1-t*t)
        d=w*(.91+.09*(1-t*t))
        if z0>.24: d=w*(.78+.22*(1-t*t))
        spec.append(((x,y,z),d,th,.009))
    timber(spec,(0,0,1),tile=1)
# Small exposed wooden dowel tips, flat circular wood end-grain distinguishes joined construction.
for s in [-1,1]:
    for z in [.084,.171,.260]:
        x=s*(.148+(z-.084)*.10);y=.095+.18*(z-.084)
        # Exposed dowel at the face of the stile; it is flush rather than metal ornament.
        P=[];N=18;offset=len(verts)
        for depth,rad in [(.001,.008),(.002,.008),(.003,.0068)]:
            P.append([(x+rad*cos(2*pi*k/N), y-depth,z+rad*sin(2*pi*k/N)) for k in range(N)])
        emit(P,2,lambda j,k:atlas(2,.16+.026*j,.2+.65*(k%N)/N),caps=(False,True))
# Retain the single paper scrap originally on the seat. A torn irregular silhouette and creased surface,
# not a new decorative object. Keep it low and partially flat.
paper=[(-.104,-.066),(-.084,-.062),(-.058,-.068),(-.026,-.058),(.016,-.067),(.028,-.046),(.025,-.009),(.019,.007),(.029,.031),(.005,.037),(-.027,.031),(-.062,.037),(-.078,.027),(-.109,.031),(-.105,.007),(-.118,-.022)]
pcenter=Vector((-.043,-.016,-.0146));a=len(verts)
verts.append(pcenter)
for x,y in paper:verts.append(Vector((x,y,-.016+.0023*abs(x)/.118+.0020*abs(y+.012)/.064+.004*max(0,(y+.012)/.05)**2)))
for i in range(len(paper)):
 ids=(a,a+1+i,a+1+(i+1)%len(paper));polys.append(ids);smooth.append(False)
 uvs.append([atlas(3,(verts[k].x+.12)/.15,(verts[k].y+.073)/.12) for k in ids])
mesh=bpy.data.meshes.new('JoinedBeechChair');mesh.from_pydata(verts,[],polys);mesh.update()
obj=bpy.data.objects.new('EmptyChair',mesh);bpy.context.collection.objects.link(obj)
uv=mesh.uv_layers.new(name='WoodGrain')
for f,uvv,sm in zip(mesh.polygons,uvs,smooth):
 f.use_smooth=sm
 for i,j in enumerate(f.loop_indices):uv.data[j].uv=uvv[i]
bm=bmesh.new();bm.from_mesh(mesh)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
for e in bm.edges:
 if e.is_manifold and e.calc_face_angle(0)>.46:e.smooth=False
bm.to_mesh(mesh);bm.free()
mat=bpy.data.materials.new('FPR_EmptyChair');mat.diffuse_color=(.34,.235,.136,1);obj.data.materials.append(mat)
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(out/'Model.fbx'),use_selection=True,object_types={'MESH'},use_mesh_modifiers=True,
 axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
