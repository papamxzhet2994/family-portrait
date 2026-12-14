"""Blender 5.2 + MakeHuman Plugin for Blender (MPFB).
Generate three different anatomies and transfer them by MakeHuman base UV index
to each actor's weighted face. Clothes, animation tracks and fingers stay bound.
The optional FP_MPFB folder contains the mpfb extension (not needed in Unity).
"""
import os
import importlib
import sys
import bpy
import math
from mathutils import Vector
from mathutils.kdtree import KDTree
from pathlib import Path

def service(name):
    for package in list(sys.modules):
        if package.endswith("mpfb.services."+name.lower()):
            return getattr(importlib.import_module(package),name)
    raise RuntimeError("Enable MPFB under Blender Extensions, then rerun the portrait exporter")

def enable():
    if os.environ.get("FP_MPFB") and not any(k.endswith("mpfb.services.humanservice") for k in sys.modules):
        import addon_utils, bl_ext.user_default
        bl_ext.user_default.__path__.append(os.environ["FP_MPFB"])
        addon_utils.enable("bl_ext.user_default.mpfb",default_set=True,persistent=True)

# The age control runs from baby to child to young adult to elderly.
CAST = {
    "Adam": (.409,.998,.39,.45, {
        "chin/chin-width-incr":.29, "chin/chin-prominent-incr":.16,
        "chin/chin-height-incr":.13, "head/head-fat-decr":.19,
        "eyes/*-eye-bag-incr":.32, "eyes/*-eye-height2-decr":.14,
        "nose/nose-hump-incr":.19, "nose/nose-width1-decr":.13,
        "nose/nose-scale-depth-incr":.16, "mouth/mouth-scale-horiz-incr":.18,
        "mouth/mouth-upperlip-volume-decr":.16, "cheek/*-cheek-bones-incr":.27,
        "cheek/*-cheek-volume-decr":.23 }),
    "Schoolboy": (.144,.90,.44,.495,{
        "chin/chin-width-decr":.08, "chin/chin-prominent-decr":.15,
        "eyes/*-eye-height2-incr":.14, "nose/nose-width1-decr":.13,
        "nose/nose-hump-incr":.06, "mouth/mouth-upperlip-volume-decr":.12,
        "head/head-scale-horiz-incr":.052, "cheek/*-cheek-volume-incr":.135,
        "nose/nose-scale-depth-decr":.16, "mouth/mouth-scale-horiz-decr":.085 }),
    "BigSister": (.193,.021,.42,.49,{
        "chin/chin-height-decr":.12, "chin/chin-width-decr":.21,
        "nose/nose-width1-decr":.10, "nose/nose-scale-depth-decr":.11,
        "mouth/mouth-scale-horiz-incr":.13, "mouth/mouth-lowerlip-volume-incr":.13,
        "eyes/*-eye-height2-incr":.095, "nose/nose-scale-vert-decr":.12,
        "cheek/*-cheek-bones-incr":.22, "cheek/*-cheek-volume-incr":.14 })
}

def uv_index(o):
    # The trimmed animation mesh has the same UV seams as the MPFB body.
    # This avoids nearest-point mismatches between the lips and eyelids.
    return {(round(v.uv.x,4),round(v.uv.y,4)):l.vertex_index
            for l,v in zip(o.data.loops,o.data.uv_layers.active.data)}

def smooth(t):
    x=max(0,min(1,t))
    return x*x*(3-2*x)

def generate(title,skin,brows,eyes,teeth,tongue,eye):
    enable()
    human,targets,paths=service("HumanService"),service("TargetService"),service("LocationService")
    age,gender,muscle,weight,details=CAST[title]
    macro=targets.get_default_macro_info_dict()
    macro.update(gender=gender,age=age,muscle=muscle,weight=weight,
                 race=dict(caucasian=.865,asian=.105,african=.03))
    human_object=human.create_human(macro_detail_dict=macro,mask_helpers=False)
    for name,value in details.items():
        for side in ('l','r') if '*' in name else ('',):
            file=Path(paths.get_mpfb_data("targets"))/(name.replace('*',side)+'.target.gz')
            if not file.is_file():raise FileNotFoundError(file)
            targets.load_target(human_object,str(file),weight=value)
    bpy.context.view_layer.update()
    key=human_object.shape_key_add(name="Family sculpt",from_mix=True)
    pts=[human_object.matrix_world@v.co for v in key.data]
    def centre(name):
        group=human_object.vertex_groups[name].index
        vertices=[pts[v.index] for v in human_object.data.vertices if any(g.group==group for g in v.groups)]
        return sum(vertices,Vector())/len(vertices)
    socket=centre('joint-l-eye')
    adult=title=="Adam"
    boy=title=="Schoolboy"
    scale=(1.054,1.055,1.068) if adult else ((1.108,1.075,1.08) if boy else (1.071,1.04,1.055))
    face=uv_index(human_object)
    links={i:face[k] for k,i in uv_index(skin).items() if k in face}
    if len(links)!=len(skin.data.vertices):
        raise RuntimeError("The skin atlas has changed. Check base UV correspondence before rebuilding.")
    bpy.data.objects.remove(human_object,do_unlink=True)
    eye=Vector(eye)
    pivot=Vector((eye.x-socket.x*scale[0],eye.y,eye.z)) if adult else Vector((0,eye.y,eye.z))
    def pose(p):
        return pivot+Vector((p.x*scale[0],(p.y-socket.y)*scale[1],(p.z-socket.z)*scale[2]))
    def update(o,fit):
        world=o.matrix_world.copy()
        local=world.inverted()
        base=[world@v.co for v in o.data.vertices]
        moved=[fit(v,i) for i,v in enumerate(base)]
        keys=o.data.shape_keys
        if keys:
            for k in keys.key_blocks:
                for i,v in enumerate(k.data):
                    delta=world@v.co-base[i]
                    if k.name in ("MouthOpen","Scream") and not adult:delta*=.665 if boy else .71
                    v.co=local@(moved[i]+delta)
        for v,p in zip(o.data.vertices,moved):v.co=local@p
        if o.data.has_custom_normals:
            bpy.context.view_layer.objects.active=o
            bpy.ops.mesh.customdata_custom_splitnormals_clear()
        o.data.update()
        return base,moved
    def head(p,i):
        if abs(p.x-pivot.x)>.17 or p.z<eye.z-.161:return p
        w=smooth((p.z-eye.z+.157)/.053)
        new=pose(pts[links[i]])
        # Blend on the neck, never at the chin. Reduce the bulk behind the ears
        # where the cushions and short hair seat against the side of the head.
        if adult:
            u=smooth((new.y+.038)/.037)*smooth((.056-abs(new.z-eye.z))/.039)
            new.x=pivot.x+(new.x-pivot.x)*(1-.035*u)
        if not adult:
            u=smooth((.013-(new.z-eye.z))/.080)*smooth((new.z-eye.z+.13)/.048)
            new.z+=u*(.0056 if boy else .0045)
            d=new.z-eye.z
            front=smooth((-.071-new.y)/.047)
            cheek=math.exp(-((abs(new.x)-.043)/.023)**2-((d+.029)/.023)**2)
            lids=math.exp(-((abs(new.x)-.028)/.018)**2-(d/.015)**2)
            new.y-=front*cheek*(.0018 if boy else .0027)
            new.y+=front*math.exp(-(new.x/.013)**2-((d+.028)/.013)**2)*(.0016 if boy else .002)
            new.z+=front*(.135 if boy else .095)*lids*(d+.001)
            new.x*=1+(.018 if boy else .028)*cheek-.016*math.exp(-((d+.071)/.019)**2)
            new.z+=front*.0016*math.exp(-((abs(new.x)-.019)/.01)**2-((d+.051)/.008)**2)
            # Keep the seam fully underneath the roll neck. At the jaw we use
            # the full anatomical width and blend below the mandibular angle.
            inset=smooth((eye.z-.089-p.z)/.028)
            seam=Vector((0,-.013,p.z))
            return seam+(p.lerp(new,w)-seam)*(1-.235*inset)
        return p.lerp(new,w)
    before,after=update(skin,head)
    # Surface fit for the tongue and teeth inside the mouth.
    near=[i for i,p in enumerate(before) if p.z>eye.z-.129 and abs(p.x-pivot.x)<.115]
    tree=KDTree(len(near))
    for i in near:tree.insert(before[i],i)
    tree.balance()
    def follow(p,i):
        moves=[(after[j]-before[j],1/(d*d+.000018)) for _,j,d in tree.find_n(p,8)]
        return p+sum((m*w for m,w in moves),Vector())/sum(w for _,w in moves)
    eyebrows(brows,skin,pivot,adult,title=='BigSister')
    for part in (teeth,tongue):
        update(part,lambda p,i:follow(p,i)+Vector((0,.006,0)))
    # Fit the independent corneas to actual joint positions, not the bridge.
    if adult:
        update(tongue,lambda p,i:p+Vector((0,.002,-.006)))
        # Keep the upper incisors rigid. The lower arc follows only the mandible.
        opened=teeth.data.shape_keys.key_blocks['Scream']
        transform=teeth.matrix_world.inverted().to_3x3()
        for v,k in zip(teeth.data.vertices,opened.data):
            z=(teeth.matrix_world@v.co).z
            low=(1852<=v.index<2860) or (v.index<1852 and z<1.574)
            lift=-.0045 if low else -.0006
            v.co+=transform@Vector((0,0,lift))
            k.co=v.co+transform@Vector((0,.010,-.027)) if low else v.co
    new=pose(socket)
    corneas(eyes,new,pivot,adult)
    if not adult:
        child_diffuse(skin,Path(__file__).resolve().parents[3]/'Assets/_Game/Resources/FamilyAlbumCut/Portrait',boy)
    skin["MakeHuman"]=title
    skin["MPFB_age"]=age
    skin["MPFB_gender"]=gender
    skin["MPFB_anatomy_points"]=sum((a-b).length>1e-5 for a,b in zip(before,after))
    print("MakeHuman",title,skin["MPFB_anatomy_points"],"eye",tuple(round(c,5) for c in new))

def corneas(eyes,centre,pivot,adult):
    # The joint drives a closed, slightly wider-than-deep sclera. Its front stays
    # inside the eyelid rim, including at the extremes of the child's gaze.
    old=eyes.data
    verts,faces,coords=[],[],[]
    n=32
    rings=16
    for side in (-1,1):
        cx=pivot.x+side*(centre.x-pivot.x)
        first=len(verts)
        for j in range(rings+1):
            t=.0002+(math.pi-.0004)*j/rings
            for i in range(n):
                a=i*math.tau/n
                dx=math.cos(a)*math.sin(t)
                dz=math.sin(a)*math.sin(t)
                verts.append(eyes.matrix_world.inverted()@Vector((
                    cx+.01575*dx,centre.y+.00042-.01345*math.cos(t),
                    centre.z-.0005+.013*dz)))
                coords.append((.5+(.478 if adult else .445)*dx+(-.042 if adult else -.021)*side,.5+.397*dz+(-.018 if adult else -.016)))
                if j:
                    v=first+(j-1)*n+i
                    w=first+(j-1)*n+(i+1)%n
                    faces.append((v,v+n,w+n,w))
        faces.append(tuple(reversed(range(first,first+n))))
        faces.append(tuple(range(len(verts)-n,len(verts))))
    mesh=bpy.data.meshes.new("Paired corneas")
    mesh.from_pydata(verts,[],faces)
    mesh.update()
    mesh.materials.append(old.materials[0])
    eyes.data=mesh
    uv=mesh.uv_layers.new(name="Iris")
    for loop in mesh.loops:uv.data[loop.index].uv=coords[loop.vertex_index]
    for poly in mesh.polygons:poly.use_smooth=True
    eyes.vertex_groups.clear()
    if adult:
        rig=eyes.find_armature()
        bpy.context.view_layer.objects.active=rig
        rig.select_set(True)
        bpy.ops.object.mode_set(mode="EDIT")
        for side in (-1,1):
            joint=rig.data.edit_bones.new("LeftEye" if side==1 else "RightEye")
            point=Vector((pivot.x+side*(centre.x-pivot.x),centre.y+.00042,centre.z-.0005))
            joint.head=rig.matrix_world.inverted()@point
            joint.tail=rig.matrix_world.inverted()@(point+Vector((0,-.042,0)))
            joint.parent=rig.data.edit_bones["Head"]
        bpy.ops.object.mode_set(mode="OBJECT")
    size=len(verts)//2
    for i,k in enumerate(("RightEye","LeftEye")):
        eyes.vertex_groups.new(name=k).add(list(range(i*size,(i+1)*size)),1,'REPLACE')

def textures(out):
    # Painterly irises and anisotropic streaks authored here for the three sculpts.
    import numpy as np
    def save(name,c):
        rows,width=c.shape[:2]
        im=bpy.data.images.new(name,width=width,height=rows)
        a=np.ones((rows,width,4),dtype='float32')
        a[:,:,:3]=np.clip(c,0,1)
        im.pixels.foreach_set(a.ravel())
        im.file_format='PNG'
        im.filepath_raw=str(out/(name+'.png'))
        im.save()
    y,x=(np.indices((256,256))+.5)/128-1
    r=np.hypot(x,y)
    a=np.arctan2(y,x)
    rings=np.sin(72*a+36*r)+.65*np.cos(92*a-16*r)+np.cos(151*a+17*r)
    col=np.array([.78,.74,.72])*(.98-.39*r**2-.13*y)[:,:,None]
    hazel=(.59+.097*rings+.4*np.exp(-((r-.254)/.11)**2)-.37*y)
    hazel*=1-.66*np.clip((r-.31)/.036,0,1)
    col[r<.354]=(np.array([.318,.239,.133])*hazel[:,:,None])[r<.354]
    col[r<.151]=np.array([.034,.022,.021])
    for u,v,rad in [(-.126,.133,.054),(.15,.168,.021)]:
        light=np.exp(-(((x-u)**2+(y-v)**2)/rad**2)**2)
        col+=light[:,:,None]*np.array([.93,.89,.77])
    save("AmberIris",col)
    y,x=(np.indices((512,256))+.5)/np.array([512,256])[:,None,None]
    t=x+.007*np.sin(math.tau*(3*x+y))+.0025*np.sin(math.tau*(3*y+9*x))
    grain=.73+.095*np.cos(41*math.tau*t)+.079*np.sin(math.tau*83*t)+.054*np.cos(math.tau*(23*t+y))
    grain+=.12*np.cos(math.tau*(y-.18+np.sin(4*math.tau*x)*.06))
    grain+=.05*np.sin(math.tau*(17*x-2*y))
    save("HairStrand",grain[:,:,None]*np.array([1,.98,.95]))

def eyebrows(o,skin,pivot,adult,girl):
    # A thin tapered arch adheres to the brow ridge and follows the worry shape.
    from mathutils.bvhtree import BVHTree
    surf=BVHTree.FromPolygons([skin.matrix_world@v.co for v in skin.data.vertices],
                              [list(p.vertices) for p in skin.data.polygons])
    verts,faces,uv=[],[],[]
    n=27
    for side in (-1,1):
        for j in range(n):
            t=j/(n-1)
            w=(.0031 if adult else (.00184 if girl else .0023))*(1-t**1.65)*min(1,(t+.05)*9)
            x=pivot.x+side*(.011+.045*t)
            z=pivot.z+(.010 if adult else .012)+(.0072 if girl else .0055)*math.sin(t*2.85)-.003*t**6
            for k in range(5):
                h=(k-2)*.5
                q=Vector((x,-.3,z+w*h))
                point,_,_,_=surf.ray_cast(q,Vector((0,1,0)))
                if not point:raise ValueError("Check brow projection")
                point.y-=.00036+.001*(1-h*h)
                verts.append(o.matrix_world.inverted()@point)
                uv.append((k*.045,t*.5))
                a=len(verts)-1
                if k and j:
                    loop=(a-6,a-1,a,a-5)
                    faces.append(loop if side==1 else tuple(reversed(loop)))
    data=bpy.data.meshes.new("Brow arcs")
    data.from_pydata(verts,[],faces)
    data.materials.append(skin.data.materials[0])
    o.data=data
    o.name="Brow arcs"
    o.vertex_groups.clear()
    o.vertex_groups.new(name="Head").add(list(range(len(verts))),1,'REPLACE')
    for f in data.polygons:f.use_smooth=True
    layer=data.uv_layers.new(name="Brow strokes")
    for loop in data.loops:layer.data[loop.index].uv=uv[loop.vertex_index]
    o.shape_key_add(name="Basis")
    key=o.shape_key_add(name="Concern")
    transform=o.matrix_world.inverted().to_3x3()
    for i,v in enumerate(key.data):
        t=(i//5%n)/(n-1)
        v.co+=transform@Vector((0,-.0006*(1-t),.0042*(1-t)**2-.001*t))
    data.update()

def preview(objects,out):
    for o in objects:
        if o.type!='MESH' or not o.name.startswith(("Hair ","Irises","Chestnut","Brow arcs","Collar rib","Fisherman")):continue
        material=o.data.materials[0].copy()
        o.data.materials[0]=material
        material.use_nodes=True
        nodes=material.node_tree.nodes
        links=material.node_tree.links
        p=next(n for n in nodes if n.type=="BSDF_PRINCIPLED")
        base=p.inputs['Base Color']
        if o.name.startswith("Fisherman"):
            shade=(.56,.31,.095) if "BigSister" in o.find_armature().name else (.62,.065,.043)
            if base.links:
                mix=nodes.new("ShaderNodeMixRGB")
                mix.blend_type='MULTIPLY'
                mix.inputs[0].default_value=1
                mix.inputs[2].default_value=tuple(9*v for v in shade)+(1,)
                links.new(base.links[0].from_socket,mix.inputs[1])
                links.new(mix.outputs[0],base)
            continue
        if o.name.startswith("Collar rib"):
            base.default_value=(.235,.118,.023,1) if "BigSister" in o.find_armature().name else (.14,.012,.008,1)
            continue
        eyes=o.name.startswith("Irises")
        image=bpy.data.images.load(str(out/("AmberIris.png" if eyes else "HairStrand.png")),check_existing=True)
        tex=nodes.new("ShaderNodeTexImage")
        tex.image=image
        multiply=nodes.new("ShaderNodeMixRGB")
        multiply.blend_type="MULTIPLY"
        multiply.inputs[0].default_value=1
        color=(1,1,1,1) if eyes else ((.053,.022,.009,1) if o.name.startswith("Brow") else tuple(material.diffuse_color))
        multiply.inputs[2].default_value=color
        links.new(tex.outputs["Color"],multiply.inputs[1])
        links.new(multiply.outputs[0],base)
        p.inputs["Roughness"].default_value=.31 if eyes else .62

def child_diffuse(skin,folder,boy):
    # UV landmarks on the MakeHuman atlas. Maintain the continuous project
    # diffuse at the neck and hands, shade the eyelid crease and cheek planes.
    import numpy as np
    old=bpy.data.images.load(str(folder.parent.parent/'FamilyV42/Textures/Sonya_Skin.jpg'),check_existing=True)
    pixels=np.empty(1024*1024*4,dtype=np.float32)
    old.pixels.foreach_get(pixels)
    rgba=pixels.reshape(1024,1024,4)
    c=np.power(np.maximum(rgba[:,:,:3],0),1/2.2)
    u,v=np.indices((1024,1024),dtype=np.float32)
    x=np.abs(u-495)
    def tone(rgb,amount):
        c[:]+=np.array(rgb,dtype=np.float32)*amount[:,:,None]
    def fall(y,r,s,t):
        return np.exp(-((v-y)/r)**2-((x-s)/t)**2)
    # Compression of blue and green in flush, colour retained in the fill light.
    tone((.047,-.075,-.046),fall(890,22,51,21))
    tone((.044,-.068,-.035),fall(894,11,0,13))
    tone((.051,-.044,-.023),fall(871,20,127,23))
    tone((-.127,-.119,-.096),fall(838,32,89,13))
    tone((-.129,-.134,-.114),fall(852,8,33,19))
    tone((-.086,-.111,-.085),fall(862,10,34,19))
    tone((-.046,-.074,-.028),fall(870,9,38,12))
    tone((.04,.024,.021),fall(878,11,36,19))
    tone((.026,-.058,-.043),fall(930,10,1,16))
    tone((-.11,-.115,-.082),fall(947,6,0,21))
    tone((-.085,-.077,-.071),fall(805,24,0,76))
    tone((.038,.017,.007),fall(824,17,0,39))
    # A scatter of tiny asymmetrical freckles instead of mirrored noise.
    rng=np.random.default_rng(4118 if boy else 2110)
    for i in range(72 if boy else 27):
        offset=rng.uniform(-59,59)
        at=882+.003*offset**2+rng.normal(0,5)
        radius=rng.uniform(.36,1.08)
        y=int(495+offset)
        window=np.s_[y-4:y+5,int(at)-4:int(at)+5]
        spot=np.exp(-((u[window]-495-offset)**2+(v[window]-at)**2)/radius**2)
        c[window]-=spot[:,:,None]*np.array([.14,.167,.136])*rng.uniform(.24,1)
    rgba[:,:,:3]=np.clip(c,0,1)
    name="SchoolboySkin" if boy else "SisterSkin"
    tex=bpy.data.images.new(name,width=1024,height=1024)
    tex.pixels.foreach_set(rgba.ravel())
    tex.file_format='JPEG'
    tex.filepath_raw=str(folder/(name+'.jpg'))
    tex.save()
    mat=skin.data.materials[0]
    for n in mat.node_tree.nodes:
        if n.type=="TEX_IMAGE":n.image=tex
