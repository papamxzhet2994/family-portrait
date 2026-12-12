"""Original FAMILY PORTRAIT child actor sculpts. Blender 5.x background authoring."""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
bpy.context.preferences.filepaths.save_version=0
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
source, output = map(Path, sys.argv[sys.argv.index("--")+1:])
def v(pt):
    x,y,z=pt
    return (x,-z,y)
def make(name, pts, faces, uv=None, smooth=True):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata([v(p) for p in pts], [], faces if name.startswith("Sclera") else [tuple(reversed(f)) for f in faces])
    mesh.update()
    o=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(o)
    for face in mesh.polygons: face.use_smooth=smooth
    if uv:
        layer=mesh.uv_layers.new(name="SkinUV")
        for f in mesh.polygons:
            for i in f.loop_indices: layer.data[i].uv=uv[mesh.loops[i].vertex_index]
    return o
def grid(name, w,h, f, smooth=True):
    points=[f(i/(w-1),j/(h-1)) for j in range(h) for i in range(w)]
    faces=[(n,n+1,n+1+w,n+w) for j in range(h-1) for i in range(w-1) for n in [j*w+i]]
    return make(name,points,faces,[(i/(w-1),j/(h-1)) for j in range(h) for i in range(w)],smooth)
def ga(x,y,cx,cy,dx,dy):
    return math.exp(-((x-cx)/dx)**2-((y-cy)/dy)**2)
def ellipse(name,c,rad,n=20,m=12):
    def f(u,t):
        a=u*2*math.pi
        z=t*math.pi
        return (c[0]+rad[0]*math.sin(z)*math.sin(a),c[1]+rad[1]*math.cos(z),c[2]+rad[2]*math.sin(z)*math.cos(a))
    return grid(name,n+1,m+1,f)
def strip(name, anchors, sizes, depth=.009):
    count=9
    def eval(u,t):
        j=min(len(anchors)-2,int(t*(len(anchors)-1)))
        k=t*(len(anchors)-1)-j
        a,b=Vector(anchors[j]),Vector(anchors[j+1])
        mid=a.lerp(b,k)
        w=sizes[j]*(1-k)+sizes[j+1]*k
        side=(b-a).cross(Vector((0,0,1)))
        if side.length<.0001: side=Vector((1,0,0))
        side.normalize()
        ang=u*math.tau
        return mid+side*(w*math.cos(ang))+Vector((0,0,depth*math.sin(ang)*max(.12,min(1,w/.009))))
    return grid(name,count,len(anchors)*4,eval)
def head(girl):
    base=(.112 if girl else .112)
    def face(u,t):
        a=u*math.tau; y=.137-t*.285
        front=max(0,math.cos(a))
        s=math.sin(math.pi*t)**.48
        width=base*s*(1-.19*ga(0,y,0,-.106,1,.038)+.07*ga(0,y,0,-.01,1,.042))
        x=width*math.sin(a)
        z=-.009+.105*s*math.cos(a)
        if front>.0:
            z+=front**3*(.014*ga(x,y,0,.068,.07,.07)
                +.028*ga(x,y,0,-.025,.018,.021)+.012*ga(x,y,0,.006,.015,.040)
                +sum(.013*ga(x,y,i*.074,-.046,.028,.027)-.017*ga(x,y,i*.046,-.002,.029,.017) for i in [-1,1])
                +.011*ga(x,y,0,-.073,.047,.018)+.012*ga(x,y,0,-.112,.043,.018))
        return x,y,z
    grid("Skin_FaceSculpt",53,39,face)
    def depth_at(x,y):
        t=max(.018,min(.982,(.137-y)/.285))
        w=base*math.sin(math.pi*t)**.48*(1-.19*ga(0,y,0,-.106,1,.038)+.07*ga(0,y,0,-.01,1,.042))
        a=math.asin(max(-.98,min(.98,x/w)))
        return face((a/math.tau)%1,t)[2]
    for i in [-1,1]:
        sx=i*.047
        ellipse("Skin_Ear",(i*.105,-.027,-.004),(.022,.035,.017),16,10)
        ellipse("Warm_EarInside",(i*.116,-.030,.013),(.008,.020,.002),14,9)
        def eye(u,t):
            x=sx+(u*2-1)*.025
            center=-.003+i*(x-sx)*.10
            v=math.sin(math.pi*u)**.86
            y=center+(t*2-1)*.0076*v
            z=depth_at(x,y)+.0015+(.0038*math.sin(math.pi*u)*math.sin(math.pi*t))
            return x,y,z
        grid("Sclera_Eye",13,7,eye)
        pupil_x=sx-i*.003
        pupil_depth=depth_at(pupil_x,-.002)
        ellipse("Iris_Eye",(pupil_x,-.002,pupil_depth+.0039),(.0078,.0071,.0026),16,10)
        ellipse("Pupil_Eye",(pupil_x,-.002,pupil_depth+.0061),(.0035,.0039,.001),12,8)
        for lid in [-1,1]:
            pts=[eye(j/8,(lid+1)/2) for j in range(9)]
            strip("Skin_LowerLid" if lid<0 else "Warm_UpperLid",pts,[.001,.002,.003,.003,.003,.003,.003,.002,.001],.0017)
        strip("Hair_Brow",[(i*.017,.020,.095),(i*.041,.026 if girl else .024,.089),(i*.064,.019,.081),(i*.076,.012,.072)],[.001,.004,.003,.001],.002)
        x=i*.012
        y=-.040
        ellipse("Warm_Nostril",(x,y,depth_at(x,y)+.0001),(.004,.0019,.00065),14,9)
    for name,row,r in (
        ("Warm_LowerLip",[(-.024,-.072),(-.012,-.075),(0,-.075),(.013,-.074),(.024,-.071)],.00125),
        ("Warm_UpperLip",[(-.024,-.071),(-.010,-.070),(0,-.071),(.010,-.070),(.024,-.071)],.00105),
    ):
        strip(name,[(x,y,depth_at(x,y)+.0003) for x,y in row],[.0005,.0018,.0019,.0018,.0005],r)
    def hair(u,t):
        a=u*math.tau
        front=max(0,math.cos(a))
        end=1.85+(.26 if girl else .10)*(1-front)-.54*front+.10*math.sin(a*4+.4)
        b=t*end
        y=.043+.119*math.cos(b)
        x=.124*math.sin(b)*math.sin(a)
        z=-.018+.119*math.sin(b)*math.cos(a)
        d=.0022*math.cos(a*17+b*6)
        return x+d*math.sin(a),y+d*.7,z+d*math.cos(a)
    grid("Hair_Crown",51,23,hair)
    for k in range(15 if girl else 17):
        u=(k+.5)/(15 if girl else 17)
        cc=math.cos(u*math.tau)
        points=[hair(u+s*u*.023,(.24+.14*(k%3))+s*(.64-.11*(k%3))) for s in [0,.28,.58,.82,1]]
        points=[(x*1.022,y+.002,z*1.022) for x,y,z in points]
        if cc>.30:
            x,y,z=points[-1]
            points.append((x+(.019 if girl else -.025)*(1-.05*(k%5)),y-(.04 if girl else .022)-.006*(k%4),z+.006))
        elif girl:
            x,y,z=points[-1]
            points.append((x*.92,y-.052-.009*(k%4),z+.002))
        strip(("HairTint" if k%4==0 else "Hair")+"_RakedLock",points,[.002]+[.008]*(len(points)-3)+[.012,.0006],.0042)
    # Close-up readable locks crossing the forehead rather than identical radial spikes.
    for sign in [-1,1]:
        for j in range(4):
            x=sign*(.014+j*.016)
            tip=(x+sign*.026,.057-j*.009-(.010 if not girl else 0),.087-j*.002)
            strip(("HairTint" if j==2 else "Hair")+"_Fringe",
                 [(x*.69,.144-j*.004,.032),(x,.120-j*.004,.077),(x+sign*.016,.083-j*.006,.096),tip],
                 [.006,.015,.013,.0007],.007)
children=[]
for name, girl in [("YoungAdam",False),("YoungSonya",True)]:
    coll=bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(coll)
    before=set(bpy.data.objects)
    head(girl)
    actors=[o for o in bpy.data.objects if o not in before]
    for o in actors:
        for c in list(o.users_collection): c.objects.unlink(o)
        coll.objects.link(o)
    children.extend(actors)
    bpy.ops.object.select_all(action="DESELECT")
    for o in actors:o.select_set(True)
    bpy.context.view_layer.objects.active=actors[0]
    bpy.ops.export_scene.fbx(filepath=str(output/(name+".fbx")), use_selection=True, axis_forward="-Z",axis_up="Y",apply_unit_scale=True,use_mesh_modifiers=True,add_leaf_bones=False,mesh_smooth_type="FACE")
    print(name,len(actors),sum(len(o.data.polygons) for o in actors))
# Material assignments in authored Blender source, independent of Unity’s scene instances.
pal={"Skin":(.46,.26,.17),"Warm":(.34,.14,.12),"Sclera":(.64,.54,.43),"Iris":(.18,.12,.08),"Pupil":(.035,.025,.02),"Hair":(.095,.064,.043),"HairTint":(.14,.091,.063)}
for key,color in pal.items():
    material=bpy.data.materials.new(key)
    material.diffuse_color=(*color,1)
    for o in children:
        if o.name.split("_")[0]==key:o.data.materials.append(material)
for c in [c for c in bpy.data.collections if c.name=="YoungSonya"]:
    c.instance_offset=(.34,0,0)
    for o in c.objects:o.location.x=.34
bpy.ops.wm.save_as_mainfile(filepath=str(source/"AlbumChildHeads.blend"))
