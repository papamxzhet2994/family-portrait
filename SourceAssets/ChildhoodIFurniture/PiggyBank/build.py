"""Original old piggy-bank; real hollow ceramic shell and fracture segments.
All coordinates Blender Z-up, game exporter Unity Y-up. Model geometry is
in metres, legacy table support and original pig box preserved."""
import bpy,sys,math,random,json,collections
from pathlib import Path
from mathutils import Vector, Matrix
from math import sin,cos,pi
out=Path(sys.argv[sys.argv.index('--')+1]);render='--render' in sys.argv
bpy.ops.wm.read_factory_settings(use_empty=True)
class Mesh:
    def __init__(self):self.v=[];self.f=[];self.uv=[];self.smooth=[]
    def add(self,v,faces,tile,tex=None,smooth=True):
        base=len(self.v);self.v.extend(v)
        lo=[min(p[i] for p in v) for i in range(3)];hi=[max(p[i] for p in v) for i in range(3)]
        size=[max(.0001,hi[i]-lo[i]) for i in range(3)]
        for face in faces:
            self.f.append(tuple(base+i for i in face));self.smooth.append(smooth)
            pts=[Vector(v[i]) for i in face];n=(pts[1]-pts[0]).cross(pts[2]-pts[0])
            k=max(range(3),key=lambda j:abs(n[j]));a,b=((1,2),(0,2),(0,1))[k]
            coords=tex if tex is not None else [((p[a]-lo[a])/size[a],(p[b]-lo[b])/size[b]) for p in v]
            self.uv.append([((tile%4+.025+.95*coords[i][0])/4,(tile//4+.025+.95*coords[i][1])/2) for i in face])
    def merge(self,other):
        base=len(self.v);self.v.extend(other.v);self.f.extend(tuple(base+i for i in f) for f in other.f)
        self.uv.extend(other.uv);self.smooth.extend(other.smooth)
    def xform(self,fn):
        self.v=[tuple(fn(Vector(v))) for v in self.v]
def loft(points,tile,sides=20):
    # vertical stack of elliptical sections, smooth capped ceramic form
    v=[];f=[];tex=[]
    for j,(cx,cy,z,rx,ry) in enumerate(points):
        for i in range(sides):
            a=2*pi*i/sides;v.append((cx+rx*cos(a),cy+ry*sin(a),z));tex.append((i/sides,j/(len(points)-1)))
    for j in range(len(points)-1):
        for i in range(sides):
            k=(i+1)%sides;f.append((j*sides+i,j*sides+k,(j+1)*sides+k,(j+1)*sides+i))
    f.append(tuple(reversed(range(sides))));f.append(tuple(range((len(points)-1)*sides,len(points)*sides)))
    m=Mesh();m.add(v,f,tile,tex);return m
def rod(points,radii,tile,sides=14):
    pts=[Vector(p) for p in points];v=[];f=[];tex=[]
    if isinstance(radii,(float,int)):radii=[radii]*len(pts)
    for j,p in enumerate(pts):
        tangent=(pts[min(j+1,len(pts)-1)]-pts[max(j-1,0)]).normalized()
        axis=Vector((0,0,1))
        if abs(axis.dot(tangent))>.97:axis=Vector((0,1,0))
        side=tangent.cross(axis).normalized();up=side.cross(tangent).normalized()
        for i in range(sides):
            a=2*pi*i/sides;v.append(tuple(p+radii[j]*(side*cos(a)+up*sin(a))));tex.append((i/sides,j/(len(pts)-1)))
    for j in range(len(pts)-1):
        for i in range(sides):
            k=(i+1)%sides;f.append((j*sides+i,j*sides+k,(j+1)*sides+k,(j+1)*sides+i))
    f.append(tuple(reversed(range(sides))));f.append(tuple(range((len(pts)-1)*sides,len(pts)*sides)))
    m=Mesh();m.add(v,f,tile,tex);return m
def oval(center,radii,tile,sides=20,rows=9):
    points=[]
    for j in range(1,rows):
        ang=-pi/2+pi*j/rows;points.append((center[0],center[1],center[2]+radii[2]*sin(ang),radii[0]*cos(ang),radii[1]*cos(ang)))
    return loft(points,tile,sides)
# Pig shell: smoothly continuous axial silhouette, including nose and head
# integrated directly in the torso rather than floating primitives.
# (x, cross-section center z, half width, half height)
profile=[
(-.3159,.646,.046,.039),(-.310,.646,.050,.042),(-.284,.650,.060,.051),
(-.259,.655,.075,.075),(-.226,.659,.093,.092),(-.188,.655,.103,.101),
(-.147,.644,.104,.108),(-.096,.631,.111,.123),(-.034,.627,.118,.137),
(.030,.626,.118,.139),(.097,.625,.112,.131),(.160,.626,.095,.113),
(.205,.633,.067,.088),(.236,.643,.040,.051),(.250,.649,.008,.017)]
def hermite(x,col):
    for i in range(len(profile)-1):
        if x<=profile[i+1][0]:break
    a,b=profile[i],profile[i+1];p=profile[max(0,i-1)];n=profile[min(len(profile)-1,i+2)]
    t=max(0,min(1,(x-a[0])/(b[0]-a[0])));d=b[0]-a[0]
    ma=(b[col]-p[col])/(b[0]-p[0]);mb=(n[col]-a[col])/(n[0]-a[0])
    return (2*t**3-3*t*t+1)*a[col]+(t**3-2*t*t+t)*d*ma+(-2*t**3+3*t*t)*b[col]+(t**3-t*t)*d*mb
xs=sorted(set([round(-.3159+(.250+.3159)*i/43,6) for i in range(44)]+[-.019,.106]))
N=48
OV=[];IV=[];OT=[];surf=[];params=[]
for j,x in enumerate(xs):
    z=hermite(x,1);wy=hermite(x,2);hz=hermite(x,3)
    for k in range(N):
        a=2*pi*k/N
        # Stagger the seam samples slightly on the actual curved surface.
        # Avoid slot vertices and end caps, where the geometry stays precise.
        protected=(j in (0,len(xs)-1) or (k in (N-1,0,1) and -.04<x<.13))
        xx=x
        aa=a
        zzcenter=hermite(xx,1);wy=hermite(xx,2);hz=hermite(xx,3)
        yy=wy*sin(aa)*(1+.018*cos(3*aa+9*xx));zz=zzcenter+hz*cos(aa)
        OV.append((xx,yy,zz));OT.append(((x-xs[0])/(xs[-1]-xs[0]),k/N))
        ix=xx + (.008 if j==0 else -.008 if j==len(xs)-1 else 0)
        IV.append((ix,yy*(1-.008/max(.012,wy)),zzcenter+(zz-zzcenter)*(1-.008/max(.012,hz))))
for j in range(len(xs)-1):
    for k in range(N):
        n=(k+1)%N
        # Real coin slot, hole through ceramic shell. Two top quads omitted
        # from outer AND inner skins and capped with raw ceramic thickness.
        if xs[j]>=-.019-1e-6 and xs[j+1]<=.106+1e-6 and k in [N-1,0]:continue
        # Split into staggered triangles before fracture assignment, so break
        # boundaries can travel obliquely rather than marching in square cells.
        aa,bb,cc,dd=j*N+k,j*N+n,(j+1)*N+n,(j+1)*N+k
        x0,x1=xs[j],xs[j+1]
        if (j+k)%2:
            surf.extend([(aa,bb,dd),(bb,cc,dd)])
            params.extend([((2*x0+x1)/3,(k+1/3)*2*pi/N),
                           ((x0+2*x1)/3,(k+2/3)*2*pi/N)])
        else:
            surf.extend([(aa,bb,cc),(aa,cc,dd)])
            params.extend([((2*x0+x1)/3,(k+2/3)*2*pi/N),
                           ((x0+2*x1)/3,(k+1/3)*2*pi/N)])
for j in [0,len(xs)-1]:
    id=len(OV);x=xs[j];z=hermite(x,1)
    OV.append((x,0,z));IV.append((x+(.008 if j==0 else -.008),0,z));OT.append((0 if j==0 else 1,.5))
    for k in range(N):
        n=(k+1)%N
        surf.append((id,j*N+k,j*N+n));params.append((x,(k+.5)*2*pi/N))
# Twelve irregular seeds arranged on the curved surface. Their shifted
# positions give long diagonal cracks, triangles and small facets instead
# of a regular rectangular grid. Angles wrap fully around the body.
seeds=[]
xcenters=[-.263,-.118,.029,.181]
offsets=[.021,-.024,.012,-.018,.032,-.020,.025,-.030,.015,-.022,.025,-.017]
angles=[.09,2.27,4.02,-.24,1.94,4.42,.19,2.34,4.09,-.12,2.03,4.38]
for i in range(12):seeds.append((xcenters[i//3]+offsets[i],angles[i]))
def label(x,a):
    def rank(i):
        cx,ca=seeds[i]
        da=(a-ca+pi)%(2*pi)-pi
        # Tiny smooth waviness makes the natural fracture line meander.
        dx=x-cx + .005*sin(4*a+11*x+i*.57)
        return (dx/.155)**2+(da/2.06)**2
    return min(range(12),key=rank)
labels=[label(x,a) for x,a in params]
def shell(indices):
    v=[];f=[];uv=[];sm=[];mapping={}
    m=Mesh()
    def vertex(layer,i):
        key=(layer,i)
        if key not in mapping:
            mapping[key]=len(v);v.append((OV if layer==0 else IV)[i])
        return mapping[key]
    edges=collections.Counter()
    for i in indices:
        face=surf[i]
        for j,a in enumerate(face):edges[tuple(sorted((a,face[(j+1)%len(face)])))]+=1
        for layer,tile in [(0,0),(1,1)]:
            seq=face if layer==0 else tuple(reversed(face))
            f.append(tuple(vertex(layer,k) for k in seq));sm.append(True)
            # UV orientation continuous along each ring, wrap locally at seam.
            vv=[OT[k] for k in seq]
            if max(t[1] for t in vv)-min(t[1] for t in vv)>.7:
                vv=[(u,w+1 if w<.2 else w) for u,w in vv]
                vv=[(u,min(1,w)) for u,w in vv]
            uv.append([((tile%4+.025+.95*u)/4,(tile//4+.025+.95*w)/2) for u,w in vv])
    for (a,b),count in edges.items():
        if count!=1:continue
        f.append((vertex(0,a),vertex(0,b),vertex(1,b),vertex(1,a)));sm.append(False)
        tile=2
        uv.append([((tile%4+.025+.95*u)/4,(tile//4+.025+.95*w)/2) for u,w in [(0,0),(1,0),(1,1),(0,1)]])
    m.v=v;m.f=f;m.uv=uv;m.smooth=sm
    return m
parts=[]
def addpart(mesh,attach):parts.append((mesh,attach))
# Four short feet stand on the original tabletop. Tapered, molded feet rather
# than separate toy cylinders; upper rings disappear into the curved belly.
for x in [-.152,.142]:
    for s in [-1,1]:
        y=s*.063
        m=loft([(x,y,.470,.030,.023),(x,y,.473,.036,.027),(x,y,.489,.037,.028),
                (x,y,.520,.033,.026),(x,y,.548,.036,.029),(x,y,.565,.045,.032)],0,20)
        addpart(m,(x,y,.535))
# Rounded sculpted ears, each pinna follows the head and softly turns outward.
for s in [-1,1]:
    m=loft([(-.196,s*.049,.707,.047,.029),(-.196,s*.061,.730,.046,.026),
            (-.192,s*.073,.752,.040,.021),(-.183,s*.086,.779,.029,.015),
            (-.166,s*.093,.799,.015,.008),(-.159,s*.095,.805,.005,.004)],0,20)
    addpart(m,(-.196,s*.065,.731))
    # Small recessed blush-painted region on the inner ear (no gross outline).
    m=oval((-.216,s*.082,.764),(.010,.012,.026),7,14,7)
    addpart(m,(-.196,s*.065,.731))
# Small hand-painted eyes follow the cheek. Dark, ceramic not googly eyes.
for s in [-1,1]:
    m=oval((-.239,s*.083,.680),(.012,.008,.013),3,18,8);addpart(m,(-.239,s*.083,.680))
    m=oval((-.312,s*.019,.647),(.004,.012,.008),3,16,8);addpart(m,(-.312,s*.019,.647))
# Delicate curled molded tail, joined to the rear shoulder.
tail=[(.232,.003,.654),(.258,.003,.660),(.279,.004,.682),(.286,.005,.703),
      (.273,.008,.720),(.252,.008,.719),(.245,.007,.704),(.253,.007,.692)]
addpart(rod(tail,[.013,.013,.012,.011,.010,.009,.007,.005],0,16),(.236,.003,.654))
# The whole pig shares one final affine fit (body and every accessory). The
# original bounds are exact; hollow-shell pieces use the same transformed vertices.
allPig=list(OV)+list(IV)+[p for m,_ in parts for p in m.v]
oldlo=(-.315897107,-.118,.470);oldhi=(.296422690,.118,.805)
mn=[min(p[i] for p in allPig) for i in range(3)];mx=[max(p[i] for p in allPig) for i in range(3)]
def fit(p):return tuple(oldlo[i]+(p[i]-mn[i])*(oldhi[i]-oldlo[i])/(mx[i]-mn[i]) for i in range(3))
OV=[fit(p) for p in OV];IV=[fit(p) for p in IV]
# Label accessories from original attachment points before final fitted positions.
piece_parts=collections.defaultdict(list)
for m,p in parts:
    x,y,z=p;a=math.atan2(y,z-hermite(x,1))%(2*pi)
    piece_parts[label(x,a)].append(m);m.xform(fit)
intact=shell(range(len(surf)))
for m,p in parts:intact.merge(m)
fractures=[]
for i in range(12):
    indices=[k for k,j in enumerate(labels) if j==i]
    assert indices
    frag=shell(indices)
    for m in piece_parts[i]:frag.merge(m)
    fractures.append(frag)
# Wooden table retained exact footprint and deck height, a real little stand
# with turned legs, bevelled slab and apron instead of a bare low-poly cube.
def rounded_box(w,d,h,center,r,tile):
    v=[];f=[];cx,cy,cz=center
    e=min(r,h*.22,w*.18,d*.18)
    for z,ww,dd,rr in [(cz-h/2,w-2*e,d-2*e,e*.5),(cz-h/2+e,w,d,e),
                     (cz+h/2-e,w,d,e),(cz+h/2,w-2*e,d-2*e,e*.5)]:
        for i,(x,y) in enumerate([(ww/2-rr,dd/2-rr),(-ww/2+rr,dd/2-rr),(-ww/2+rr,-dd/2+rr),(ww/2-rr,-dd/2+rr)]):
            for j in range(4):
                a=i*pi/2+j*pi/6;v.append((cx+x+rr*cos(a),cy+y+rr*sin(a),z))
    n=len(v)//4
    f.append(tuple(reversed(range(n))))
    for j in range(3):
        for i in range(n):
            k=(i+1)%n;f.append((j*n+i,j*n+k,(j+1)*n+k,(j+1)*n+i))
    f.append(tuple(range(3*n,4*n)))
    m=Mesh();m.add(v,f,tile,smooth=False);return m
table=Mesh()
table.merge(rounded_box(.490,.409,.043,(0,0,.4455),.008,4))
table.merge(rounded_box(.442,.361,.024,(0,0,.412),.005,5))
for sx in [-1,1]:
    for sy in [-1,1]:
        x=sx*.188;y=sy*.150
        table.merge(loft([(x,y,0,.022,.021),(x,y,.012,.027,.025),(x*.995,y*.995,.042,.022,.021),
            (x*.98,y*.98,.068,.024,.022),(x*.96,y*.96,.094,.018,.018),
            (x*.95,y*.95,.315,.019,.018),(x*.93,y*.93,.366,.029,.027),
            (x*.93,y*.93,.416,.025,.025)],4,16))
for sy in [-1,1]:table.merge(rounded_box(.390,.022,.065,(0,sy*.143,.389),.004,5))
for sx in [-1,1]:table.merge(rounded_box(.022,.295,.065,(sx*.177,0,.389),.004,5))
# A few small thin ceramic remnants stay on the tabletop. These are tiny
# fractured chips, not duplicates of the full 12 flying segments.
residue=Mesh()
rng=random.Random(968)
for i,src in enumerate([2,4,7,9,10]):
    frag=fractures[src]
    # only a curved open-shell sliver scaled small; no large duplicate silhouette.
    chunk=Mesh();chunk.merge(frag)
    cen=Vector(tuple(sum(p[k] for p in chunk.v)/len(chunk.v) for k in range(3)))
    angle=.6+i*1.7
    rot=Matrix.Rotation(angle,3,'Z')@Matrix.Rotation((i%3)*.65+.65,3,'X')
    chunk.xform(lambda v:rot@(v-cen)*(.30+.04*(i%3)))
    lo=min(p[2] for p in chunk.v)
    offset=Vector((-.155+i*.079,rng.uniform(-.12,.12),.468-lo))
    chunk.xform(lambda v:v+offset);residue.merge(chunk)
# One atlas material; physical thickness and clay are atlas regions, not fake lighting.
mat=bpy.data.materials.new('FP_PiggyCeramicAtlas');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');p.inputs['Roughness'].default_value=.65
for name,slot in [('PiggyAlbedo','Base Color'),('PiggyMetallic','Metallic'),('PiggyNormal','Normal')]:
    t=mat.node_tree.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(out/(name+'.png')))
    if slot!='Base Color':t.image.colorspace_settings.name='Non-Color'
    if slot=='Normal':
        n=mat.node_tree.nodes.new('ShaderNodeNormalMap');n.inputs['Strength'].default_value=.50;mat.node_tree.links.new(t.outputs['Color'],n.inputs['Color']);mat.node_tree.links.new(n.outputs['Normal'],p.inputs['Normal'])
    else:mat.node_tree.links.new(t.outputs['Color'],p.inputs[slot])
    if slot=='Metallic':
        rough=mat.node_tree.nodes.new('ShaderNodeMath');rough.operation='SUBTRACT';rough.inputs[0].default_value=1;mat.node_tree.links.new(t.outputs['Alpha'],rough.inputs[1]);mat.node_tree.links.new(rough.outputs[0],p.inputs['Roughness'])
def object_of(name,mesh,pivot=False):
    v=mesh.v
    c=Vector((0,0,0))
    if pivot:c=Vector(tuple(sum(p[k] for p in v)/len(v) for k in range(3)))
    m=bpy.data.meshes.new(name+'Geometry');m.from_pydata([tuple(Vector(p)-c) for p in v],[],mesh.f);m.update()
    o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);o.location=c
    uv=m.uv_layers.new(name='UVMap')
    for poly,coords,s in zip(m.polygons,mesh.uv,mesh.smooth):
        poly.use_smooth=s
        for idx,u in zip(poly.loop_indices,coords):uv.data[idx].uv=u
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
    m.materials.append(mat);m.calc_loop_triangles()
    print(name,len(m.vertices),len(m.loop_triangles),'min area',min(t.area for t in m.loop_triangles),flush=True)
    return o
def export(name,objects):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:o.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True, axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,bake_anim=False,add_leaf_bones=False,object_types={'MESH'},use_mesh_modifiers=True,path_mode='RELATIVE')
    for o in objects:bpy.data.objects.remove(o,do_unlink=True)
if not render:
    export('Intact',[object_of('Table',table),object_of('PiggyBank',intact)])
    export('Broken',[object_of('Table',table),object_of('Ceramic chips',residue)])
    export('Fracture',[object_of('Shard_%02d'%(i+1),f,True) for i,f in enumerate(fractures)])
    print('EXPORT COMPLETE')
    sys.exit(0)
# Actual Blender previews from the same generated game geometry.
scene=bpy.context.scene
scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.cycles.samples=14;scene.cycles.use_denoising=True
scene.render.threads_mode='FIXED';scene.render.threads=1
scene.render.resolution_x=1000;scene.render.resolution_y=680;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new("Preview World");scene.world.color=(.10,.10,.10)
def aim(o,target):o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
def area(n,pos,power,color,size):
    data=bpy.data.lights.new(n,'AREA');data.energy=power;data.color=color;data.shape='DISK';data.size=size
    o=bpy.data.objects.new(n,data);scene.collection.objects.link(o);o.location=pos;aim(o,(0,0,.45))
area('Warm window',(-2.2,-2.8,4.0),380,(1,.84,.69),2.7)
area('Cool fill',(2.4,-1.7,3.8),290,(.66,.82,1),2.9)
area('Rear edge',(0,2.2,2.8),220,(.92,.96,1),2)
bpy.ops.mesh.primitive_plane_add(size=200, location=(0,0,-.002))
floor=bpy.context.object;floor.name='Studio floor'
fmat=bpy.data.materials.new('Studio slate');fmat.diffuse_color=(.08,.085,.09,1);floor.data.materials.append(fmat)
camdata=bpy.data.cameras.new('Preview camera');cam=bpy.data.objects.new('Preview camera',camdata);scene.collection.objects.link(cam);scene.camera=cam
camdata.type='ORTHO'
a=object_of('Table intact',table);a.location.x=-.58
b=object_of('Pig intact',intact);b.location.x=-.58
c=object_of('Table broken',table);c.location.x=.58
d=object_of('Small ceramic chips',residue);d.location.x=.58
# Exploded arrangement demonstrates actual 12 shell pieces at their center pivots.
for i,frag in enumerate(fractures):
    o=object_of('Fracture_%02d'%i,frag,True)
    p=o.location.copy()
    # Fan apart radially from the former center, reveal inner shell/cut edges.
    ray=Vector((p.x+.015,p.y,p.z-.63))
    o.location += Vector((.58,0,.03))+ray*.85
    o.rotation_euler=(.42*sin(i*1.4),.35*cos(i*2.4),.25*sin(i*.9))
preview=out.parent.parent/'Previews'
cam.location=(-3.0,-5.7,2.8);aim(cam,(0,0,.46));camdata.ortho_scale=2.10
scene.render.filepath=str(preview/'PiggyBank_3quarter.png');bpy.ops.render.render(write_still=True)
cam.location=(0,-6,.43+6*math.tan(math.radians(52)));aim(cam,(0,0,.43));camdata.ortho_scale=2.10
scene.render.filepath=str(preview/'PiggyBank_52deg.png');bpy.ops.render.render(write_still=True)
print('COMPLETE')
