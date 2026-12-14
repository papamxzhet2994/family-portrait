"""Original portrait meshes and expression targets for the Family Album siblings.
Blender coordinates are in metres, with the child's face pointing toward -Y.
The same routine can run on a copy in the MCP review scene or in the FBX exporter.
"""
import bpy
import math
from math import sin, cos, pi, exp
from mathutils import Vector, Matrix

def sculpt(scene, objects, girl):
    rig = next(o for o in objects if o.type == "ARMATURE")
    offset = rig.matrix_world.translation.copy()
    find = lambda prefix: next(o for o in objects if o.name.startswith(prefix))
    eye = (rig.matrix_world @ rig.data.bones["LeftEye"].head_local - offset).z
    head = (rig.matrix_world @ rig.data.bones["Head"].head_local - offset).z
    neck = (rig.matrix_world @ rig.data.bones["Neck"].head_local - offset).z
    objects=list(objects)
    for o in objects[:]:
        if o.name.startswith(("Short layered", "Chestnut lock", "Enamel clip", "Neck rib")):
            objects.remove(o)
            bpy.data.objects.remove(o, do_unlink=True)

    def smooth(x):
        x = max(0, min(1,x))
        return x*x*(3-2*x)
    def fall(d, r):
        return exp(-((d/r)**2))
    def reshape(o, transform):
        world = o.matrix_world.copy()
        local = world.inverted()
        keys = o.data.shape_keys
        for points in [k.data for k in keys.key_blocks] if keys else [o.data.vertices]:
            for p in points:
                p.co = local @ (transform(world @ p.co - offset) + offset)
        if keys:
            for v, p in zip(o.data.vertices,keys.key_blocks[0].data):
                v.co = p.co
        o.data.update()

    # Each expression receives exactly the same change to the resting anatomy.
    def face(p):
        x,y,z = p
        d = z-eye
        limit = smooth((z-neck)/.045)
        front = smooth((-y-.05)/.046)
        jaw = fall(d+.062,.038)
        cheek = fall(abs(x)-.046,.026)*fall(d+.026,.026)
        lids = front*fall(abs(x)-.031,.020)*fall(d,.019)
        nose = front*fall(x,.015)*fall(d+.021,.019)
        a = 1 if girl else 1.04
        q = Vector((x*(1+(.022 if girl else .041)*jaw+.009*cheek+.038*fall(d-.057,.08)),
                    y-.002*cheek*front+.0025*nose+.002*front*jaw-.001*lids,
                    z+.001*jaw+(.008 if girl else .012)*smooth((d-.027)/.087)))
        q.z += (.087*a)*d*lids
        q.x += .034*x*lids
        q.x *= 1-.08*fall(d+.079,.015)*smooth((abs(x)-.038)/.028)
        return p.lerp(q,limit)
    skin, brows = find("Anatomical"),find("Eyebrows")
    for item in (skin,brows,find("Irises"),find("Teeth"),find("Tongue")):
        reshape(item,face)

    # A worried inner brow, tense lower lid and two different mouth shapes.
    def expression(o,label,change):
        if not o.data.shape_keys:o.shape_key_add(name="Basis",from_mix=False)
        k=o.shape_key_add(name=label,from_mix=False)
        world=o.matrix_world.copy()
        local=world.inverted().to_3x3()
        for v in k.data:
            x,y,z=world@v.co-offset
            if z>neck and y<-.073:v.co+=local@Vector(change(x,y,z-eye))
    def worry(x,y,d):
        inner = fall(abs(x)-.014,.024)*fall(d-.014,.019)
        outer = fall(abs(x)-.058,.014)*fall(d-.012,.019)
        return (0,-.002*inner,.0058*inner-.002*outer+.0022*fall(d+.009,.008))
    for o in (skin,brows):
        expression(o,"Concern",worry)
    def lip(x,y,d):
        w=fall(abs(x)-.022,.014)*fall(d+.052,.015)
        return (0,-.001*w,-.0029*w)
    expression(skin,"Tremble",lip)
    expression(skin,"RoundVowel",lambda x,y,d:(-.21*x*fall(x,.028)*fall(d+.05,.022),-.004*fall(x,.026)*fall(d+.05,.022),0))

    # Blouse and jumper are tailored over the weighted elbow and torso loops.
    def tailor(p):
        x,y,z=p
        sleeve=smooth((abs(x)-.105)/.07)
        fold=.004*sin(133*z+32*x)*fall(z-neck+.28,.068)
        front=smooth((-y-.025)/.04)
        drape=.019*fall(z-neck+.28,.068)-.014*fall(z-neck+.157,.053)
        y += (1-sleeve)*(-drape*front+fold*.65)
        return Vector((x*(1+(.055 if girl else .12)*(1-sleeve)*fall(z-neck+.21,.16)),y,z))
    reshape(find("Fisherman"),tailor)

    # Everything below is skinned geometry, including the highlights along the locks.
    # Pool strips by finish and bone to keep the Unity renderer count small.
    groups={}
    def surface(name,joint,verts,faces):
        vs,fs=groups.setdefault((name,joint),([],[]))
        i=len(vs)
        vs.extend(verts)
        fs.extend([tuple(i+k for k in f) for f in faces])
    def tube(name,joint,points,radii,depth=1,axis=(0,-1,0),sides=8):
        pts=[Vector(p) for p in points]
        vs=[];fs=[]
        for i,p in enumerate(pts):
            along=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
            across=Vector(axis).cross(along)
            if across.length<.05:across=Vector((1,0,0)).cross(along)
            across.normalize()
            normal=along.cross(across)
            for k in range(sides):
                t=k*2*pi/sides
                vs.append(p+radii[i]*(across*cos(t)+normal*(depth*sin(t))))
                if i:
                    a=(i-1)*sides+k;b=(i-1)*sides+(k+1)%sides
                    fs.append((a,b,b+sides,a+sides))
        fs.extend([tuple(reversed(range(sides))),tuple(range(len(vs)-sides,len(vs)))])
        surface(name,joint,vs,fs)
    def line(name,joint,pts,r):
        tube(name,joint,pts,[r]*len(pts),sides=6)
    def sweep(name,joint,points,radii,depth,axis):
        # Catmull-Rom controls for the sweep of each lock, including the taper.
        path=[];rr=[]
        p=[Vector(x) for x in points]
        for j in range(len(p)-1):
            a=p[max(0,j-1)]; b=p[j]; c=p[j+1]; d=p[min(j+2,len(p)-1)]
            for step in range(3):
                t=step/3
                path.append(.5*(2*b+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t))
                rr.append(radii[j]*(1-t)+radii[j+1]*t)
        tube(name,joint,path+[p[-1]],rr+[radii[-1]],depth,axis)
    root="Head"
    # Crown with a cut back, a high temple and a widow's peak.
    n=48; vs=[]; fs=[]
    h=.126 if girl else .121
    for k in range(14):
        for j in range(n):
            angle=2*pi*j/n
            f=cos(angle)
            edge=1.79-.58*f-.06*cos(angle*3)+.033*sin(5*angle)
            theta=.007+(edge-.007)*k/13
            vs.append((.087*sin(angle)*sin(theta),-.037-.106*f*sin(theta),eye+.006+h*cos(theta)))
            if k:
                a=(k-1)*n+j;b=(k-1)*n+(j+1)%n
                fs.append((a,a+n,b+n,b))
    fs.append(tuple(range(n)))
    surface("Hair base",root,vs,fs)
    # Sweep forward from a broken part. Individual tips sit above the eyebrows.
    for i in range(37):
        u=(i-18)/18
        side=1 if u>(.57 if girl else -.4) else -1
        part=.041 if girl else -.023
        x=.078*u
        jitter=sin(9.78*i)
        end=eye+.037+.009*sin(2.49*i)+.009*jitter-.018*abs(u)**3
        if girl:end=eye+.039+.031*sin(2.79*u+.64)-.017*abs(u)**4
        curve=(.023 if girl else .013)*side
        pts=[(part*.75+x*.24,-.059,eye+h-.005+.005*jitter),
             (x*.48+.48*part,-.102,eye+.109-.018*u*u+.005*jitter),
             (x-curve*.8,-.135+.029*u*u,eye+.077+.004*jitter),
             (x+curve*.21,-.151+.034*u*u,end+.019),
             (x+curve*.63+.005*jitter,-.145+.034*u*u,end)]
        sweep("Hair copper" if i%7 in (1,5) else "Hair lock",root,pts,
              [.009,.013,.011,.006,.0003],.29,(0,-1,0))
    for side in (-1,1):
        for j in range(11):
            a=(.98+j*.206)*side
            sn=sin(a); cs=cos(a)
            hem=eye-(.049 if not girl else .079)-.013*sin(j*2.67)
            if j<3:hem+=.059
            pts=[(sn*.016,-.037-cs*.036,eye+h-.003),
                 (sn*.067,-.039-cs*.092,eye+.106),
                 (sn*.085,-.037-cs*.111,eye+.066),
                 (sn*.089,-.038-cs*.111,eye+.009),
                 (sn*.083+side*.009*sin(j*2),-.031-cs*.118,hem)]
            sweep("Hair lock" if j%3 else "Hair copper",root,pts,[.009,.020,.020,.014,.0008],.39,(sn,-cs,0))
        if girl:
            # Braids are interleaved ribbons with an enamel bow at each end.
            for j in range(3):
                pts=[]
                for k in range(29):
                    u=k/28
                    a=2*pi*(j/3+u*1.9)
                    pts.append((side*(.086+.011*cos(a)+.03*u),-.032+.010*sin(a)-.031*u,eye-.017-u*.177))
                tube("Hair lock" if j else "Hair copper",root,pts,[.013-.005*k/28 for k in range(29)],.95,(0,-1,0))
            x=side*.116
            line("Ribbon",root,[(x-.02,-.062,eye-.184),(x+.02,-.062,eye-.184)],.008)
            for dx in (-1,1):
                line("Ribbon",root,[(x,-.062,eye-.185),(x+dx*.028,-.067,eye-.175),(x+dx*.028,-.066,eye-.193),(x,-.062,eye-.185)],.0045)
        else:
            for k in range(3):
                sweep("Hair lock",root,[(.008*side,-.06,eye+.129),(.023*side,-.022,eye+.146),
                    ((.048+k*.006)*side,.031-k*.02,eye+.116+k*.003)],[.016,.009,.001],.65,(0,-1,0))
    if girl:
        for i in range(2):
            line("Ribbon",root,[(.048,-.143,eye+.056+i*.011),(.073,-.121,eye+.075+i*.011),(.085,-.084,eye+.084+i*.011)],.003)
    # Rolled neck with a continuous return edge, following the lower neck.
    vs=[];fs=[];n=80
    for j,(r,z) in enumerate(((.074,-.039),(.069,-.024),(.065,-.006),(.064,.013),
                               (.062,.020),(.059,.021),(.052,.018),(.049,-.004))):
        for i in range(n):
            a=2*pi*i/n
            d=r+.00095*cos(a*40)
            vs.append((d*sin(a),-.013-d*.95*cos(a),neck+.75*z-.022*cos(a)-.003))
            if j:
                k=j*n+i;l=j*n+(i+1)%n
                fs.append((k-n,l-n,l,k))
    surface("Collar rib","Neck",vs,fs)
    colors={"Hair base":(.017,.007,.004),"Hair lock":(.066,.022,.009),"Hair copper":(.093,.037,.018),
            "Ribbon":(.52,.037,.021),"Cream piping":(.79,.62,.39),"Collar rib":(.23,.05,.024)}
    for (name,joint),(vs,fs) in groups.items():
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata(vs,[],fs)
        mesh.update()
        uv=mesh.uv_layers.new(name='Weave')
        for loop in mesh.loops:
            i=loop.vertex_index
            p=vs[i]
            uv.data[loop.index].uv=((i%80)/80,(i//80)/8) if name=='Collar rib' else ((i%8)*.04,(p[2]-eye)*2.65+.54)
        for poly in mesh.polygons:poly.use_smooth=True
        obj=bpy.data.objects.new(name,mesh)
        scene.collection.objects.link(obj)
        obj.parent=rig
        obj.matrix_world=Matrix.Translation(offset)
        group=obj.vertex_groups.new(name=joint)
        group.add(list(range(len(vs))),1.0,"REPLACE")
        obj.modifiers.new("Skin","ARMATURE").object=rig
        mat=bpy.data.materials.new(name)
        tint=Vector(colors[name])
        if girl and name.startswith("Hair"):tint*=1.62
        mat.diffuse_color=(*tint,1)
        mat.use_nodes=True
        surface_node=next(n for n in mat.node_tree.nodes if n.type=="BSDF_PRINCIPLED")
        surface_node.inputs["Base Color"].default_value=mat.diffuse_color
        surface_node.inputs["Roughness"].default_value=.68
        mesh.materials.append(mat)
        obj["album_review"]="BigSister" if girl else "Schoolboy"
