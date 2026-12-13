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
        a = 1 if girl else 1.16
        q = Vector((x*(1+(.038 if girl else .06)*jaw+.015*cheek+.038*fall(d-.057,.08)),
                    y-.005*cheek*front+.0025*nose+.002*front*jaw-.0035*lids,
                    z+(.002 if girl else .003)*jaw+(.008 if girl else .012)*smooth((d-.027)/.087)))
        q.z += (.16*a)*d*lids
        q.x += .07*x*lids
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
        return (0,-.002*inner,.0095*inner-.002*outer+.0022*fall(d+.009,.008))
    for o in (skin,brows):
        expression(o,"Concern",worry)
    def lip(x,y,d):
        w=fall(abs(x)-.022,.014)*fall(d+.052,.015)
        return (0,-.001*w,-.0048*w)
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
    h=.142 if girl else .138
    for k in range(14):
        for j in range(n):
            angle=2*pi*j/n
            f=cos(angle)
            edge=1.79-.58*f-.06*cos(angle*3)+.033*sin(5*angle)
            theta=.007+(edge-.007)*k/13
            vs.append((.094*sin(angle)*sin(theta),-.041-.115*f*sin(theta),eye+.006+h*cos(theta)))
            if k:
                a=(k-1)*n+j;b=(k-1)*n+(j+1)%n
                fs.append((a,a+n,b+n,b))
    fs.append(tuple(range(n)))
    surface("Hair base",root,vs,fs)
    # Uneven bangs. Sonya wears a swept fringe, Adam has loose pieces over the brow.
    for i in range(-5,6):
        x=.0145*i
        part=.038 if girl else -.025
        end=eye+.036+.009*cos(i*2.31)+.009*abs(i/5)
        if girl:end+=.011+.023*sin(i*.58+.7)
        drift=.016 if girl else .013*sin(i*1.41)
        pts=[(part*.83+x*.22,-.064,eye+h+.006),
             (x*.62+part*.41,-.119,eye+.12-.017*abs(i/5)),
             (x-.7*drift,-.159+.027*(i/5)**2,eye+.081),
             (x,-.161+.030*(i/5)**2,eye+.053),
             (x+drift,-.15+.018*(i/5)**2,min(eye+.055,end))]
        sweep("Hair copper" if i in (-4,1,4) else "Hair lock",root,pts,
              [.009,.019,.016,.010,.0008],.49,(0,-1,0))
    for side in (-1,1):
        for j in range(11):
            a=(.98+j*.206)*side
            sn=sin(a); cs=cos(a)
            hem=eye-(.056 if not girl else .092)-.013*sin(j*2.67)
            if j<3:hem+=.059
            pts=[(sn*.016,-.037-cs*.036,eye+h+.002),
                 (sn*.067,-.039-cs*.092,eye+.117),
                 (sn*.092,-.041-cs*.119,eye+.066),
                 (sn*.096,-.038-cs*.122,eye+.009),
                 (sn*.091+side*.009*sin(j*2),-.031-cs*.118,hem)]
            sweep("Hair lock" if j%3 else "Hair copper",root,pts,[.009,.022,.021,.015,.001],.55,(sn,-cs,0))
        if girl:
            # Braids are interleaved ribbons with an enamel bow at each end.
            for j in range(3):
                pts=[]
                for k in range(29):
                    u=k/28
                    a=2*pi*(j/3+u*1.9)
                    pts.append((side*(.086+.014*cos(a)+.03*u),.023+.013*sin(a)+.016*u,eye-.017-u*.177))
                tube("Hair lock" if j else "Hair copper",root,pts,[.013-.005*k/28 for k in range(29)],.95,(0,-1,0))
            x=side*.116
            line("Ribbon",root,[(x-.02,.041,eye-.184),(x+.02,.041,eye-.184)],.008)
            for dx in (-1,1):
                line("Ribbon",root,[(x,.031,eye-.185),(x+dx*.028,.026,eye-.175),(x+dx*.028,.018,eye-.193),(x,.031,eye-.185)],.0045)
        else:
            for k in range(3):
                sweep("Hair lock",root,[(.008*side,-.06,eye+.129),(.023*side,-.022,eye+.146),
                    ((.048+k*.006)*side,.031-k*.02,eye+.116+k*.003)],[.016,.009,.001],.65,(0,-1,0))
    if girl:
        for i in range(2):
            line("Ribbon",root,[(.048,-.143,eye+.056+i*.011),(.073,-.121,eye+.075+i*.011),(.085,-.084,eye+.084+i*.011)],.003)
    # Rolled ribbed collar and a contrasting edge stitched along the yoke.
    for k in range(4):
        path=[]
        for j in range(41):
            a=j*pi/20
            path.append((.061*sin(a),-.012-.061*cos(a),neck-.011-.022*cos(a)+k*.004))
        tube("Cream piping" if k in (0,3) else "Collar rib","Neck",path,[.004]*len(path),1,(0,0,1))
    for side in (-1,1):
        path=[(side*x,y,neck+z) for x,y,z in [(.012,-.074,-.031),(.049,-.068,-.049),(.081,-.059,-.047),(.108,-.05,-.043)]]
        line("Cream piping","Spine2",path,.0032)
        if girl:
            tube("Cream piping","Spine2",path,[.005,.028,.021,.004],.24,(0,-1,0))
    if not girl:
        # A mended seam at the left shoulder.
        for i in range(4):
            x=.065+.008*i
            line("Collar rib","Spine2",[(x,-.082+i*.003,neck-.087),(x+.004,-.084+i*.003,neck-.075)],.0018)
    colors={"Hair base":(.017,.007,.004),"Hair lock":(.066,.022,.009),"Hair copper":(.093,.037,.018),
            "Ribbon":(.52,.037,.021),"Cream piping":(.79,.62,.39),"Collar rib":(.23,.05,.024)}
    for (name,joint),(vs,fs) in groups.items():
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata(vs,[],fs)
        mesh.update()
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
