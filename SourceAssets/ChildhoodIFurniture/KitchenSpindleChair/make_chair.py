"""Generate a hand-shaped wooden kitchen chair, Blender 4.x.
Front = +Y, up = Z. Exact fitted legacy mesh envelope, no physics components.
Run from project root: blender -b -P SourceAssets/ChildhoodIFurniture/KitchenSpindleChair/make_chair.py
"""
import bpy, math, pathlib
from mathutils import Vector
from math import sin, cos, pi
OUT=pathlib.Path.cwd()/'Assets/_Game/Resources/ChildhoodIFurniture/KitchenSpindleChair'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('FP_SpindleChair_Wood');mat.diffuse_color=(.36,.19,.085,1)
parts=[]
def finish(name,v,f,uvs):
    m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update()
    o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);m.materials.append(mat)
    layer=m.uv_layers.new(name='Directional grain')
    for p,coords in zip(m.polygons,uvs):
        p.use_smooth=True
        for li,uv in zip(p.loop_indices,coords):layer.data[li].uv=uv
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
    parts.append(o)
def atlas(u,v,tile):
    return ((tile%2+.035+.93*u)*.5,(tile//2+.035+.93*v)*.5)
def turned(name,points,tile,N=14,oval=1):
    """Sweep shaped turning profile along bent axis or joinery curve."""
    v=[];f=[];uv=[]
    for i,(p,r) in enumerate(points):
        p=Vector(p)
        d=(Vector(points[min(i+1,len(points)-1)][0])-Vector(points[max(i-1,0)][0])).normalized()
        basis=d.cross(Vector((0,1,0)))
        if basis.length<.05:basis=d.cross(Vector((0,0,1)))
        basis.normalize();other=d.cross(basis).normalized()
        for j in range(N):
            a=2*pi*j/N
            v.append(tuple(p+r*(basis*cos(a)+other*sin(a)*oval)))
    def side_uv(j,i):return atlas(j/N,i/(len(points)-1),tile)
    for i in range(len(points)-1):
        for j in range(N):
            f.append((i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j))
            uv.append([side_uv(j,i),side_uv(j+1,i),side_uv(j+1,i+1),side_uv(j,i+1)])
    for i,r in [(0,True),(len(points)-1,False)]:
        js=list(range(N))
        if r:js.reverse()
        f.append(tuple(i*N+j for j in js));uv.append([atlas(.5+.18*cos(j*2*pi/N),.5+.18*sin(j*2*pi/N),tile) for j in js])
    finish(name,v,f,uv)
def seat():
    # Steam-softened trapezoid, carved shallow saddle, pronounced rounded lip.
    n=64;v=[];f=[];uv=[]
    rings=[(.055,.432),(.35,.434),(.63,.442),(.83,.451),(.96,.458),(1.,.452),(1.014,.444),(1.,.430),(.97,.416),(.90,.410),(.055,.409)]
    for k,(s,z) in enumerate(rings):
        for j in range(n):
            a=j*2*pi/n;y=.203*math.copysign(abs(sin(a))**.45,sin(a));x=.211*math.copysign(abs(cos(a))**.45,cos(a))
            x*=.94+.10*(y/.203); x*=s; y*=s
            shape=.006*(1-(x/.22)**2)*max(0,y/.21)
            v.append((x+.0018*sin(3*a)*s,y+.004,z+shape))
    def uvxy(i):x,y,z=v[i];return atlas(.5+y/.45,.5+x/.47,0)
    for k in range(len(rings)-1):
        for j in range(n):
            q=(k*n+j,k*n+(j+1)%n,(k+1)*n+(j+1)%n,(k+1)*n+j);f.append(q);uv.append([uvxy(i) for i in q])
    for k in (0,len(rings)-1):
        q=tuple(k*n+j for j in range(n));f.append(q);uv.append([uvxy(i) for i in q])
    finish('Sculpted saddle seat',v,f,uv)
seat()
# Turned paired legs, slightly flared at foot and visibly curved at transitions.
for sx in (-1,1):
    for sy in (-1,1):
        rr=[(0,.014),(.009,.015),(.026,.013),(.072,.013),(.15,.016),(.18,.022),(.19,.022),(.20,.015),(.26,.018),(.30,.025),(.325,.025),(.34,.020),(.39,.020),(.442,.022)]
        pp=[]
        for z,r in rr:
            t=z/.442;x=sx*(.176-.026*t+.013*sin(pi*t));y=sy*(.174-.023*t+.008*sin(pi*t))-.006
            pp.append(((x,y,z),r))
        turned('Carved '+('front' if sy>0 else 'back')+' leg',pp,1)
        if sy<0:
            # Back posts match rear legs visually, leaning away from seat.
            pr=[(0,.022),(.03,.022),(.06,.018),(.17,.016),(.2,.019),(.22,.020),(.23,.015),(.34,.014),(.40,.017),(.425,.019)]
            turned('Bent outer back post',[((sx*(.151+.019*q/.425),-.153-.057*q/.425,.431+q),r) for q,r in pr],1)
# Front and side stretchers form credible mortised joinery, no cross-grid clutter.
def rail(name,a,b,tile=1):
    a=Vector(a);b=Vector(b); profile=[(0,.012),(.09,.013),(.13,.009),(.27,.010),(.5,.015),(.72,.010),(.87,.009),(.91,.013),(1,.012)]
    turned(name,[(a.lerp(b,t),r) for t,r in profile],tile,12)
rail('Central front stretcher',(-.166,.164,.175),(.166,.164,.175))
for sx in (-1,1):rail('Side stretcher',(sx*.165,.163,.203),(sx*.165,-.163,.203))
rail('Rear stretcher',(-.166,-.164,.175),(.166,-.164,.175))
# Three narrower tapered carved back spindles plus the two outer posts.
for x in (-.084,0,.084):
    height=.421 if x==0 else .412
    profile=[(0,.010),(.08,.013),(.16,.011),(.23,.008),(.35,.008),(.43,.012),(.49,.016),(.54,.014),(.6,.009),(.72,.008),(.82,.011),(.90,.013),(1,.010)]
    turned('Lathe spindle',[((x*(1+.055*t),-.147-.055*t+.010*sin(pi*t),.438+height*t),r) for t,r in profile],1)
# Carved bowed crest board with an eased oval cross section and scalloped lower edge.
# Local cross-section is custom exponent rather than box rounding.
v=[];f=[];uv=[];N=24;K=28
for k in range(K+1):
    t=k/K;x=(2*t-1)*.201
    arch=.038*(1-(2*t-1)**2);y=-.201+.022*(1-(2*t-1)**2)
    height=.044+.008*(1-(2*t-1)**2)
    taper=.88+.12*sin(pi*t)
    for j in range(N):
        a=j*2*pi/N;z=.852+arch+height*.5*math.copysign(abs(sin(a))**.55,sin(a))*taper
        yy=y+.023*math.copysign(abs(cos(a))**.55,cos(a))*taper
        v.append((x,yy,z))
for k in range(K):
    for j in range(N):
        f.append((k*N+j,k*N+(j+1)%N,(k+1)*N+(j+1)%N,(k+1)*N+j));uv.append([atlas(j/N,k/K,0),atlas((j+1)/N,k/K,0),atlas((j+1)/N,(k+1)/K,0),atlas(j/N,(k+1)/K,0)])
for k in (0,K):
    f.append(tuple(k*N+j for j in range(N)));uv.append([atlas(.5+.2*cos(j*2*pi/N),.5+.2*sin(j*2*pi/N),0) for j in range(N)])
finish('Bent crown rail',v,f,uv)
# Original old chair has a single dark pin in the centre of its top rail.
turned('Dark wooden centre pin',[((0,-.165,.884),.010),((0,-.159,.884),.009),((0,-.155,.884),.004)],2,12)
# Visible joinery pegs, sunk into seat apron edge.
for x in (-.143,.143):
    turned('Seat front dowel',[((x,.197,.429),.0064),((x,.205,.429),.006),((x,.208,.429),.004)],2,10)
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join()
obj=bpy.context.object;obj.name='FP_SpindleChair_Authored';obj.data.name='KitchenSpindleChairMesh'
verts=obj.data.vertices;lo=Vector([min(x.co[i] for x in verts) for i in range(3)]);hi=Vector([max(x.co[i] for x in verts) for i in range(3)])
target_lo=Vector((-.215,-.225,0));target_hi=Vector((.215,.21,.9112457))
for vertex in verts:vertex.co=Vector(tuple(target_lo[i]+(vertex.co[i]-lo[i])*(target_hi[i]-target_lo[i])/(hi[i]-lo[i]) for i in range(3)))
mod=obj.modifiers.new('Triangulation','TRIANGULATE');mod.quad_method='BEAUTY';mod.ngon_method='BEAUTY';bpy.ops.object.modifier_apply(modifier=mod.name);obj.data.calc_loop_triangles();assert all(t.area>=1e-12 for t in obj.data.loop_triangles)
bpy.ops.export_scene.fbx(filepath=str(OUT/'Model.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_space_transform=False,add_leaf_bones=False,bake_anim=False,path_mode='AUTO',mesh_smooth_type='FACE')
print('Authored',len(obj.data.vertices),'vertices',len(obj.data.loop_triangles),'triangles')
