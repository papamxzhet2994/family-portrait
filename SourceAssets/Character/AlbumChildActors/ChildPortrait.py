"""Original portrait meshes and expression targets for the Family Album siblings.
Blender coordinates are in metres, with the child's face pointing toward -Y.
The same routine can run on a copy in the MCP review scene or in the FBX exporter.
"""
import bpy
import math
from math import sin, exp
from mathutils import Vector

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
