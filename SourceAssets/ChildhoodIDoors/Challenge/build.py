"""Original 4-type Childhood I door set. Export exact legacy Blender-space
AABB and original hinge pivot: X<0, front +Y, height +Z. Unity import uses Y-up.
No scene objects are exported; full and cut variants physically separate."""
import bpy,sys,math,json,os
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi
out=Path(sys.argv[sys.argv.index('--')+1]);render='--render' in sys.argv
(out/'Challenge').mkdir(parents=True,exist_ok=True)
atlas=out if (out/'DoorAlbedo.png').exists() else Path(os.environ.get('FP_PROJECT_ROOT',str(Path(__file__).resolve().parents[3])))/'Assets/_Game/Resources/ChildhoodIDoors'
bpy.ops.wm.read_factory_settings(use_empty=True)
V=[];F=[];UV=[];SM=[]
def add(v,faces,tile,tex=None,smooth=True):
    start=len(V);V.extend(v)
    mins=[min(p[i] for p in v) for i in range(3)];maxs=[max(p[i] for p in v) for i in range(3)]
    sz=[max(.0001,maxs[i]-mins[i]) for i in range(3)]
    for face in faces:
        F.append(tuple(start+i for i in face));SM.append(smooth)
        pts=[Vector(v[i]) for i in face]
        norm=(pts[1]-pts[0]).cross(pts[2]-pts[0]);k=max(range(3),key=lambda j:abs(norm[j]))
        a,b=((1,2),(0,2),(0,1))[k]
        coords=tex if tex is not None else [((p[a]-mins[a])/sz[a],(p[b]-mins[b])/sz[b]) for p in v]
        UV.append([((tile%4+.025+.95*coords[i][0])/4,(tile//4+.025+.95*coords[i][1])/2) for i in face])
def round_loop(w,h,r,detail=3):
    r=min(r,w*.45,h*.45);hw,hh=w/2,h/2
    pts=[]
    for i,(x,z) in enumerate([(hw-r,hh-r),(-hw+r,hh-r),(-hw+r,-hh+r),(hw-r,-hh+r)]):
        for j in range(detail+1):
            a=i*pi/2+j*pi/(2*detail);pts.append((x+r*cos(a),z+r*sin(a)))
    return pts
def box(x0,x1,y0,y1,z0,z1,tile,edge=.014,detail=3):
    w=x1-x0;d=y1-y0;h=z1-z0;e=min(edge,w*.225,h*.225,d*.38)
    cx=(x0+x1)/2;cz=(z0+z1)/2;v=[];fs=[]
    for yy,ww,hh,rr in [(y0,w-2*e,h-2*e,max(.0002,e*.6)),(y0+e,w,h,e*1.5),(y1-e,w,h,e*1.5),(y1,w-2*e,h-2*e,max(.0002,e*.6))]:
        for x,z in round_loop(ww,hh,rr,detail):v.append((cx+x,yy,cz+z))
    n=len(v)//4
    fs.append(tuple(reversed(range(n))))
    for j in range(3):
        for i in range(n):
            k=(i+1)%n;fs.append((j*n+i,j*n+k,(j+1)*n+k,(j+1)*n+i))
    fs.append(tuple(3*n+i for i in range(n)))
    add(v,fs,tile, smooth=False)
def rod(points,radii,tile,sides=12):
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
    add(v,f,tile,tex)
def plate(points,back,front,tile,bevel=.004):
    # Closed polygon, bevel rim; points in XZ plane, keep the relief solid.
    n=len(points);cx=sum(x for x,z in points)/n;cz=sum(z for x,z in points)/n
    v=[];f=[]
    for y,fac in [(back,.96),(back+bevel,1),(front-bevel,1),(front,.96)]:
        v.extend([(cx+(x-cx)*fac,y,cz+(z-cz)*fac) for x,z in points])
    f.append(tuple(reversed(range(n))))
    for j in range(3):
        for k in range(n):
            l=(k+1)%n;f.append((j*n+k,j*n+l,(j+1)*n+l,(j+1)*n+k))
    # Fan from centroid avoids invalid tessellation across concave stars.
    c=len(v);v.append((cx,front,cz))
    for k in range(n):f.append((c,3*n+k,3*n+(k+1)%n))
    add(v,f,tile,smooth=False)
def medal(cx,cz,ry,rx,front,tile,star=0):
    pts=[]
    for i in range(24 if not star else star*2):
        ang=2*pi*i/(24 if not star else star*2);q=.43 if star and i%2 else 1
        pts.append((cx+rx*q*cos(ang),cz+ry*q*sin(ang)))
    plate(pts,front-.016,front,tile,.004)
def screw(x,z,y,tile=3,r=.014,d=.010):
    rod([(x,y-d,z),(x,y,z),(x,y+d*.25,z)],[r,r,r*.75],tile,10)
def band(x0,x1,z0,z1,tile=2,y=.043):
    box(x0,x1,y,y+.020,z0,z1,tile,.007)
    for x in [x0+.055,x1-.055]:
        screw(x,(z0+z1)/2,y+.021,3 if tile==3 else 7,.014,.006)
def panel(x0,x1,z0,z1,outer,inner,front=.042):
    # Thick raised rails surround a recessed field; grain is real mapped texture.
    box(x0,x1,front-.016,front,z0,z1,outer,.012)
    box(x0+.035,x1-.035,front-.009,front+.009,z0+.035,z1-.035,inner,.01)
    box(x0+.075,x1-.075,front+.005,front+.014,z0+.075,z1-.075,inner,.014)
def hinge(z,cut=False):
    if cut: return
    rod([(0,.039,z-.063),(0,.039,z+.063)],.018,2,12)
    box(-.106,-.010,.041,.057,z-.050,z+.050,2,.005)
    screw(-.078,z-.027,.061,7,.008,.003);screw(-.078,z+.027,.061,7,.008,.003)
def handle(kind,cut=False):
    z=.30 if cut else 1.08
    x=-1.38
    # Backplate bounded by legacy handle and lock position.
    if cut:
        box(x-.065,x+.065,.039,.081,z-.095,z+.10,3 if kind!='Boss' else 2,.008)
        screw(x,z+.06,.084,7,.011,.002);return
    tile=3 if kind!='Boss' else 2
    w=.103 if kind!='Treasure' else .145
    box(x-w/2,x+w/2,.041,.067,z-.105,z+.115,tile,.012)
    screw(x,z+.081,.069,7,.012,.003);screw(x,z-.073,.069,7,.012,.003)
    if kind=='Boss':
        # Heavy steel pull; grip proud enough for a real hand.
        rod([(x,.061,z+.115),(x,.105,z+.103),(x,.145,z+.064),(x,.153,z-.055),(x,.104,z-.104),(x,.062,z-.115)],.022,2,14)
    elif kind=='Treasure':
        medal(x,z,.080,.072,.089,3)
        pts=[(x+.075*cos(2*pi*i/20),.132,z-.06+.075*sin(2*pi*i/20)) for i in range(21)]
        rod(pts,.017,3,10)
        rod([(x,.068,z+.048),(x,.141,z+.048)],.021,3)
    else:
        rod([(x,.066,z+.026),(x,.12,z+.026),(x,.149,z+.026),(x+.055,.149,z+.026),(x+.15,.146,z+.012)],.021,3,14)
        # small keyhole engraved as a dark inset, not another gameplay lock.
        medal(x,z-.042,.017,.012,.072,2)
        box(x-.006,x+.006,.069,.073,z-.073,z-.045,2,.003)
def make_leaf(kind,cut):
    top=.467 if cut else 2.521;bottom=.015
    wood={'Ordinary':0,'Boss':0,'Shop':4,'Treasure':6,'Challenge':7}[kind]
    # Stable 1.578m slab, with a thin backing, physically separate stiles and rails.
    box(-1.578,-.005,-.031,.020,bottom,top,wood,.013)
    # A quiet, readable back face: proud details remain inside the old depth.
    box(-1.53,-.043,-.032,-.025,bottom+.025,top-.025,wood,.003)
    for x0,x1 in [(-1.578,-1.43),(-.155,-.005)]:
        box(x0,x1,.019,.042,bottom,top,wood,.012)
    zrail=.10 if cut else .17
    box(-1.46,-.13,.019,.042,bottom,bottom+zrail,wood,.01)
    box(-1.46,-.13,.019,.042,top-zrail,top,wood,.01)
    if cut:
        if kind=='Ordinary':
            panel(-1.40,-.18,.12,.35,0,1,.038)
        if kind=='Boss':
            for j in range(5):box(-1.42+j*.25,-1.20+j*.25,.020,.040,.095,.37,0,.005)
            band(-1.53,-.045,.18,.27,2,.040)
            medal(-.79,.325,.055,.055,.066,2);screw(-.79,.325,.067,7,.017)
        if kind=='Shop':
            panel(-1.36,-.22,.11,.34,4,4,.038)
            box(-1.41,-.19,.043,.056,.075,.105,3,.006)
        if kind=='Treasure':
            panel(-1.36,-.22,.12,.35,6,6,.037)
            band(-1.53,-.045,.068,.11,3,.041)
            medal(-.79,.235,.092,.13,.073,3,4)
        if kind=='Challenge':
            # The low cutaway retains the same rehearsal door's plain kick panel.
            panel(-1.39,-.19,.11,.35,7,0,.038)
            box(-1.44,-.145,.044,.058,.075,.132,2,.006)
            # Small matte drum medallion / two mallets on the low panel, no new lock.
            medal(-.79,.235,.072,.135,.064,1)
            rod([(-.89,.066,.235),(-.69,.066,.235)],.009,2,8)
            for x in [-.84,-.74]:rod([(x,.069,.19),(x,.069,.28)],.008,2,8)
        # Match the reverse face to its type, with shallow geometry inside the legacy depth.
        backTile = 2 if kind=="Boss" else 3 if kind=="Treasure" else 4 if kind=="Shop" else 7 if kind=="Challenge" else 1
        box(-1.43,-.16,-.0415,-.030,.15,.31,backTile,.004)
        handle(kind,True)
        return
    for z in [.26,1.30,2.29]:hinge(z)
    if kind=='Ordinary':
        # Classic apartment door: four panels with wide rails.
        for x0,x1 in [(-1.41,-.84),(-.75,-.18)]:
            panel(x0,x1,.24,1.00,0,1,.038)
            panel(x0,x1,1.20,2.31,0,1,.038)
        box(-1.433,-.145,.020,.042,1.005,1.19,0,.009)
        # subtle dark inset edge on the reverse side rather than protrusion.
        for z0,z1 in [(.25,1.0),(1.2,2.30)]:
            for x0,x1 in [(-1.4,-.84),(-.74,-.18)]:
                box(x0,x1,-.041,-.031,z0,z1,1,.004)
    elif kind=='Boss':
        # Old reinforced store-room door, not a futuristic armor panel.
        for i in range(5):box(-1.42+i*.25,-1.185+i*.25,.020,.039,.19,2.32,0,.006)
        for z in [.32,1.08,1.96,2.22]:band(-1.54,-.055,z,z+.104,2,.041)
        for xx in [-1.49,-.103]:
            box(xx-.044,xx+.044,.041,.064,.17,2.40,2,.006)
            for z in [.27,.61,.94,1.34,1.71,2.11,2.35]:screw(xx,z,.066,7,.021,.005)
        # Heavy diagonal braces readable without written signage.
        for index,(a,b) in enumerate([((-1.37,.49),(-.23,1.17)),((-1.37,1.17),(-.23,.49))]):
            x0,z0=a;x1,z1=b;dx=x1-x0;dz=z1-z0;n=math.hypot(dx,dz);ox=-dz/n*.043;oz=dx/n*.043
            plate([(x0+ox,z0+oz),(x1+ox,z1+oz),(x1-ox,z1-oz),(x0-ox,z0-oz)],.044+index*.009,.067+index*.009,2,.005)
        medal(-.79,1.62,.27,.25,.072,2)
        medal(-.79,1.62,.208,.193,.085,7)
        medal(-.79,1.62,.12,.12,.097,2,4)
        for a in range(8):
            screw(-.79+.205*cos(a*pi/4),1.62+.205*sin(a*pi/4),.088,7,.018,.004)
        for z in [.35,1.11,1.99]:box(-1.54,-.05,-.041,-.021,z,z+.09,2,.006)
    elif kind=='Shop':
        # A frosted transom and slender painted glazing bars say small shop.
        panel(-1.39,-.19,.22,.93,4,4,.038)
        box(-1.40,-.18,.020,.044,1.04,1.20,4,.011)
        box(-1.38,-.20,.029,.052,1.24,2.30,1,.013)
        box(-1.31,-.27,.048,.057,1.31,2.23,5,.008)
        for x in [-1.0,-.58]:box(x-.022,x+.022,.057,.066,1.29,2.25,4,.006)
        box(-1.32,-.26,.057,.067,1.72,1.775,4,.005)
        box(-1.42,-.16,.042,.058,.075,.136,3,.008)
        # Brass oval shop sign; counter-scale motif (geometry, no typography).
        box(-1.01,-.57,.049,.069,1.046,1.18,3,.012)
        rod([(-.95,.072,1.10),(-.63,.072,1.10)],.008,2,8)
        for x in [-.89,-.70]: medal(x,1.073,.022,.044,.077,2)
        box(-.81,-.77,.070,.080,1.07,1.155,2,.004)
        for x in [-1.0,-.58]:box(x-.020,x+.020,-.0415,-.028,1.29,2.25,4,.003)
        box(-1.31,-.27,-.039,-.030,1.31,2.23,5,.003)
    elif kind=='Challenge':
        # Worn backstage/rehearsal door. Muted reddish painted wood with shallow
        # recessed stage-like upper panels and a small hand-built drum/mallet emblem.
        # It is neither the fortified Boss leaf nor the ornamental Treasure lock.
        panel(-1.39,-.19,.22,.91,7,0,.038)
        box(-1.44,-.145,.043,.058,.075,.143,2,.006)
        for x0,x1 in [(-1.40,-.82),(-.76,-.18)]:
            panel(x0,x1,1.20,2.29,7,1,.038)
            # Narrow routed vertical flutes of the old wood, like stage panels.
            for i in range(3):
                x=x0+.13+i*.135;box(x-.012,x+.012,.052,.066,1.31,2.16,7,.005)
        box(-1.43,-.15,.019,.042,.965,1.17,7,.01)
        # Modest flat plaque: original rhythm drum and mallets silhouette, no lettering.
        box(-1.07,-.51,.045,.066,1.53,1.97,2,.012)
        medal(-.79,1.73,.125,.169,.079,1)
        box(-.951,-.629,.078,.088,1.674,1.759,7,.007)
        rod([(-.965,.090,1.672),(-.615,.090,1.672)],.012,1,10)
        rod([(-.965,.090,1.757),(-.615,.090,1.757)],.012,1,10)
        for x in [-.858,-.723]:rod([(x,.092,1.674),(x,.092,1.756)],.008,2,8)
        for a,b in [((-.94,.091,1.91),(-.68,.091,1.81)),((-.64,.094,1.91),(-.89,.094,1.81))]:
            rod([a,b],.010,1,10);rod([a,(a[0],a[1]+.003,a[2]+.014)],.020,2,10)
        for x in [-1.025,-.555]:
            for z in [1.575,1.927]:screw(x,z,.069,7,.013,.003)
        for x0,x1 in [(-1.40,-.82),(-.76,-.18)]:box(x0,x1,-.041,-.030,1.21,2.29,7,.006)
        box(-1.43,-.15,-.041,-.028,.085,.141,2,.005)
    else:
        # Distinct hand-carved cabinet door. Brass bands and a raised lock
        # escutcheon are the treasure cue, not bright emissive color.
        panel(-1.40,-.18,.23,1.13,6,6,.037)
        panel(-1.40,-.18,1.30,2.31,6,6,.037)
        for z in [.18,1.16,2.36]:band(-1.52,-.065,z,z+.046,3,.043)
        for x in [-1.43,-.15]:
            box(x-.024,x+.024,.043,.064,.21,2.35,3,.006)
        # Sunburst medallion and four corner foliate brass motifs.
        medal(-.79,1.81,.32,.29,.071,7)
        medal(-.79,1.81,.278,.252,.088,3)
        medal(-.79,1.81,.234,.216,.104,6)
        medal(-.79,1.81,.204,.188,.117,3,8)
        medal(-.79,1.81,.063,.063,.132,7)
        for x in [-1.28,-.30]:
            for z in [.37,1.0,1.45,2.17]:
                medal(x,z,.082,.065,.077,3,4)
        # The large decorative lock is integral to the door; the runtime
        # blocked-state indicator remains its original separate object.
        box(-1.50,-1.25,.04,.073,.96,1.22,3,.015)
        medal(-1.375,1.09,.073,.058,.085,7)
        for x in [-1.46,-1.29]:screw(x,1.19,.078,7,.012,.006)
        medal(-.79,1.81,.23,.21,-.0255,3,8)
        for z in [.18,1.16,2.36]:box(-1.52,-.065,-.0415,-.031,z,z+.046,3,.004)
    handle(kind)
def make_frame(kind,cut):
    z0=0 if cut else -.001;top=.484 if cut else 2.626
    outer=.922 if cut else .94
    y0=-.18 if cut else -.165;y1=.18 if cut else .22
    # Keep inner aperture at original 0.762m per side. Jambs only for cut shell.
    inner=.762
    tile={'Ordinary':0,'Boss':2,'Shop':4,'Treasure':6,'Challenge':7}[kind]
    for s in [-1,1]:
        a,b=sorted([s*inner,s*outer])
        jambTop=top if cut else 2.523
        box(a,b,y0,y1-.019,z0,jambTop,tile,.012)
        xa,xb=sorted([s*(inner+.018),s*(outer-.014)])
        box(xa,xb,y1-.023,y1,z0+.013,jambTop-.013,1 if kind=='Ordinary' else tile,.007)
        if kind=='Boss':
            for z in ([.14,.36] if cut else [.17,.52,.88,1.24,1.60,1.97,2.28,2.47]):
                screw(s*(inner+outer)/2,z,y1+.007,7,.022,.007)
        elif kind=='Treasure':
            box(xa,xb,y1-.010,y1+.009,z0+.015,z0+.063,3,.007)
            if not cut:
                for z in [.24,1.17,2.36]:medal(s*(inner+outer)/2,z,.046,.048,y1+.013,3,4)
        elif kind=='Shop':
            box(xa,xb,y1-.010,y1+.009,z0+.018,z0+.077,3,.007)
        elif kind=='Challenge':
            box(xa,xb,y1-.009,y1+.004,z0+.016,z0+.090,2,.005)
            if not cut:
                for z in [.26,1.14,2.33]:screw(s*(inner+outer)/2,z,y1+.003,7,.012,.003)
    if not cut:
        box(-outer,outer,y0,y1-.019,2.523,top,tile,.012)
        box(-outer+.014,outer-.014,y1-.023,y1,2.557,top-.015,1 if kind=='Ordinary' else tile,.008)
        if kind=='Treasure':
            for x in [-.68,0,.68]:medal(x,2.581,.031,.057,y1+.012,3,4)
        if kind=='Boss':
            for x in [-.74,-.45,0,.45,.74]:screw(x,2.577,y1+.007,7,.025,.007)
        if kind=='Shop':
            box(-.68,.68,y1-.010,y1+.009,2.560,2.587,3,.004)
        if kind=='Challenge':
            box(-.68,.68,y1-.010,y1+.003,2.558,2.586,2,.004)
# Create PBR material shared by all actual FBX. Unity metadata references matching atlas.
mat=bpy.data.materials.new('FP_ChildhoodDoorAtlas');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');p.inputs['Roughness'].default_value=.65
for name,slot in [('DoorAlbedo','Base Color'),('DoorMetallic','Metallic'),('DoorNormal','Normal')]:
    t=mat.node_tree.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(atlas/(name+'.png')))
    if slot!='Base Color':t.image.colorspace_settings.name='Non-Color'
    if slot=='Normal':
        n=mat.node_tree.nodes.new('ShaderNodeNormalMap');n.inputs['Strength'].default_value=.68;mat.node_tree.links.new(t.outputs['Color'],n.inputs['Color']);mat.node_tree.links.new(n.outputs['Normal'],p.inputs['Normal'])
    else:mat.node_tree.links.new(t.outputs['Color'],p.inputs[slot])
    if slot=='Metallic':
        rough=mat.node_tree.nodes.new('ShaderNodeMath');rough.operation='SUBTRACT';rough.inputs[0].default_value=1;mat.node_tree.links.new(t.outputs['Alpha'],rough.inputs[1]);mat.node_tree.links.new(rough.outputs[0],p.inputs['Roughness'])
bounds={
'Leaf': ((-1.582,-.0415,.015),(.018,.175,2.521)),
'LeafCut': ((-1.583,-.0425,.015),(-.005,.086,.467)),
'Frame': ((-.94,-.165,-.001),(.94,.22,2.626)),
'FrameCut': ((-.922,-.18,0),(.922,.18,.484))}
def bake(kind,name):
    V.clear();F.clear();UV.clear();SM.clear()
    cut=name.endswith('Cut')
    (make_leaf if name.startswith('Leaf') else make_frame)(kind,cut)
    # Fit final bounding box only to the actual import envelope. No object-level
    # transforms; pivot remains hinge x0 for leaf, center of opening for frame.
    lo,hi=bounds[name];a=[min(p[i] for p in V) for i in range(3)];b=[max(p[i] for p in V) for i in range(3)]
    v=[tuple(lo[i]+(p[i]-a[i])*(hi[i]-lo[i])/(b[i]-a[i]) for i in range(3)) for p in V]
    m=bpy.data.meshes.new(kind+name+'Geometry');m.from_pydata(v,[],F);m.update()
    obj=bpy.data.objects.new(kind+name,m);bpy.context.collection.objects.link(obj)
    uv=m.uv_layers.new(name='UVMap')
    for poly,coords,smooth in zip(m.polygons,UV,SM):
        poly.use_smooth=smooth
        for loop_i,c in zip(poly.loop_indices,coords):uv.data[loop_i].uv=c
    bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);bpy.context.view_layer.objects.active=obj
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
    m.materials.append(mat);m.calc_loop_triangles()
    print(kind,name,len(m.vertices),len(m.loop_triangles),'min area',min(t.area for t in m.loop_triangles),flush=True)
    if not render:
        bpy.ops.export_scene.fbx(filepath=str(out/kind/(name+'.fbx')),use_selection=True, axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,bake_anim=False,add_leaf_bones=False,object_types={'MESH'},use_mesh_modifiers=True,path_mode='RELATIVE')
        bpy.data.objects.remove(obj,do_unlink=True)
    return obj
kinds=['Ordinary','Challenge'] if render else ['Challenge']
models={}
for i,kind in enumerate(kinds):
    for name in bounds:
        obj=bake(kind,name)
        if render:
            models[(kind,name)]=obj
if not render:print('EXPORT COMPLETE');sys.exit(0)

# two actual Blender contact sheets. Full model view then full+cut gameplay.
scene=bpy.context.scene
scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.cycles.samples=14;scene.cycles.use_denoising=True
scene.render.threads_mode='FIXED';scene.render.threads=2
scene.render.resolution_x=1200;scene.render.resolution_y=900;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new("Preview World");scene.world.color=(.10,.10,.10)
def aim(o,target):o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
def area(n,pos,power,color,size):
    data=bpy.data.lights.new(n,'AREA');data.energy=power;data.color=color;data.shape='DISK';data.size=size
    o=bpy.data.objects.new(n,data);scene.collection.objects.link(o);o.location=pos;aim(o,(0,0,1.1))
area('Warm window',(-4,7,9),2200,(1,.84,.69),7)
area('Cool fill',(5,2,6),1800,(.64,.82,1),6)
area('Rear edge',(0,-4,5),1700,(.92,.96,1),5)
bpy.ops.mesh.primitive_plane_add(size=200, location=(0,0,-.005))
floor=bpy.context.object;floor.name='Studio floor'
fmat=bpy.data.materials.new('Studio slate');fmat.diffuse_color=(.08,.085,.09,1);floor.data.materials.append(fmat)
camdata=bpy.data.cameras.new('Preview camera');cam=bpy.data.objects.new('Preview camera',camdata);scene.collection.objects.link(cam);scene.camera=cam
camdata.type='ORTHO'
for i,kind in enumerate(kinds):
    x=(i-.5)*2.48
    for name in bounds:
        obj=models[(kind,name)];obj.location=(x+(.788 if name.startswith('Leaf') else 0),0,0)
        obj.hide_render=name.endswith('Cut')
cam.location=(2.0,13,6.0);aim(cam,(0,0,1.22));camdata.ortho_scale=6.2
preview=out
bpy.ops.file.pack_all();bpy.ops.wm.save_as_mainfile(filepath=str(out/'ChallengeDoorReview.blend'))
scene.render.filepath=str(preview/'ChallengeDoor_Original_New_ThreeQuarter.png');bpy.ops.render.render(write_still=True)
# Same camera angle as gameplay, paired actual full and cut variants.
for i,kind in enumerate(kinds):
    for name in bounds:
        obj=models[(kind,name)];obj.hide_render=False;obj.location.y=2.3 if name.endswith('Cut') else 0
cam.location=(0,12,1.0+12*math.tan(math.radians(52)));aim(cam,(0,0.6,1.0));camdata.ortho_scale=6.7
scene.render.filepath=str(preview/'ChallengeDoor_Original_New_Game52.png');bpy.ops.render.render(write_still=True)
print('COMPLETE')
