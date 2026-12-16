"""Blender 5.2 --background --factory-startup --python SchoolSatchel.py -- <HeroProps>"""
import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector


output = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
bpy.ops.wm.read_homefile(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
scene = bpy.context.scene
scene.unit_settings.system = "METRIC"
palette = {
    "Canvas": "A3493A", "Piping": "452823", "Webbing": "374758",
    "Stitch": "D5B676", "Patch": "286377", "Paper": "E3D0A1",
    "Brass": "AE915D", "BrassDark": "715941", "Leather": "664638",
}
materials = {}
for name, code in palette.items():
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = tuple((int(code[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
    mat.metallic = .65 if name.startswith("Brass") else 0
    mat.roughness = .4 if mat.metallic else .86
    materials[name] = mat

# Draw in millimetres, with the front pocket on +Z in the Unity rig.
# Merge the details of each finish to keep the runtime renderer count small.
def group(title):
    collection = bpy.data.collections.new(title)
    scene.collection.children.link(collection)
    return collection


def mesh(material, points, faces):
    v, f = parts.setdefault((section, material), ([], []))
    start = len(v)
    v.extend([(-x*.001,-z*.001,y*.001) for x,y,z in points])
    f.extend(tuple(start+i for i in face) for face in faces)


def sweep(material, rings, closed=False):
    n = len(rings[0])
    points = sum(rings, [])
    faces = []
    for row in range(len(rings) if closed else len(rings)-1):
        i, j = row*n, ((row+1)%len(rings))*n
        for k in range(n):
            l = (k+1)%n
            faces.append((i+k, i+l, j+l, j+k))
    if not closed:
        faces.extend([tuple(range(n)), tuple(range(len(points)-n,len(points)))])
    mesh(material, points, faces)


def rim(x,y,w,h,r,z):
    ring = []
    for i,(sx,sy) in enumerate(((1,1),(-1,1),(-1,-1),(1,-1))):
        for k in range(5):
            a = (i+k/4)*math.pi*.5
            ring.append((x+sx*(w*.5-r)+math.cos(a)*r,y+sy*(h*.5-r)+math.sin(a)*r,z))
    return ring


def panel(material,x,y,w,h,r,back,front):
    b = min(.55*r, (front-back)*.28)
    sweep(material,[rim(x,y,w-2*s,h-2*s,r-s,z)
                    for s,z in ((b,back),(0,back+b),(0,front-b),(b,front))])


def cord(material,points,r,closed=False):
    rings = []
    p = list(map(Vector,points))
    for i,centre in enumerate(p):
        tangent = (p[(i+1)%len(p) if closed else min(i+1,len(p)-1)] -
                   p[i-1 if closed else max(0,i-1)]).normalized()
        axis = Vector((0,0,1)) if abs(tangent.z)<.88 else Vector((0,1,0))
        u = tangent.cross(axis).normalized()*r
        v = tangent.cross(u)
        rings.append([centre+math.cos(k*math.pi/3)*u+math.sin(k*math.pi/3)*v for k in range(6)])
    sweep(material,rings,closed)


def belt(material,path,width,depth,axis):
    p = list(map(Vector,path))
    rings = []
    for i,centre in enumerate(p):
        tangent = (p[min(i+1,len(p)-1)]-p[max(0,i-1)]).normalized()
        v = tangent.cross(Vector(axis)).normalized()*(depth*.5)
        u = v.cross(tangent).normalized()*(width*.5)
        rings.append([centre-u-v,centre+u-v,centre+u+v,centre-u+v])
    sweep(material,rings)


parts = {}
section = group("Satchel")
panel("Canvas",0,143,266,284,39,-70,67)
panel("Webbing",0,128,240,222,31,57,99)
panel("Canvas",0,108,224,158,24,85,110)
panel("Leather",0,27,246,52,19,51,83)
panel("Canvas",0,189,238,126,24,94,119)
cord("Piping",rim(0,143,258,276,36,55),3.7,True)
cord("Piping",rim(0,108,216,148,20,108),2.9,True)
cord("Piping",rim(0,189,231,119,22,116),3,True)
for x in range(-91,92,9):
    cord("Stitch",[(x,137,119.7),(x+5,137,119.7)],.69)
    cord("Stitch",[(x,241,119.7),(x+5,241,119.7)],.69)
for x in (-77,77):
    panel("Leather",x,124,27,86,8,105,124)
    cord("Brass",rim(x,114,32,28,5,126),2.45,True)
    panel("BrassDark",x,141,12,12,5,123,126)
    panel("Brass",x,141,8,8,3,125,127)
    cord("Brass",[(x,100,128),(x,119,128)],1.9)
    for y in range(148,162,5):
        for dx in (-9,9):
            cord("Stitch",[(x+dx,y,124.4),(x+dx,y+3,124.4)],.55)

# Sewn-on badge of a small rocket and two stars.
panel("Paper",0,189,84,66,21,118,121)
panel("Patch",0,189,78,60,18,120,122)
def applique(colour,xy,z):
    sweep(colour,[[(x,y,h) for x,y in xy] for h in (z,z+1.1)])


applique("Canvas",[(-4,193),(-1,174),(22,175),(9,188)],122)
applique("Stitch",[(11,185),(24,166),(6,176)],122)
applique("Paper",[(-18,210),(-6,204),(9,187),(3,179),(-14,196)],123)
panel("Patch",-6,197,7,7,3,124,125)
for x,y in [(-23,182),(20,203)]:
    applique("Paper",[(x,y+6),(x+2,y+1),(x+6,y),(x+1,y-2),(x,y-6),
                       (x-2,y-1),(x-6,y),(x-1,y+2)],123)
cord("Piping",rim(0,143,264,282,37,5),4,True)
cord("BrassDark",rim(0,143,265,283,37,5),2,True)
cord("Brass",[(110,280,4),(118,277,5),(132,258,10),(133,252,11),(125,254,12),(112,276,8)],2)
belt("Webbing",[(-58,281,0),(-48,306,0),(-34,313,0),(31,313,0),(47,305,0),(58,281,0)],22,9,(0,0,1))
for x in (-58,58):
    panel("Leather",x,283,29,12,4,-18,18)
    cord("BrassDark",rim(x,289,23,9,3,10),2,True)
for s in (-1,1):
    for i in range(6):
        cord("Piping",[(s*132,87+i*12,-20),(s*135,93+i*12,32)],1.4)
    belt("Webbing",[(s*83,255,-66),(s*84,241,-91),(s*96,214,-100)],34,6,(1,0,0))
    if s==1:
        section = group("Intact")
    belt("Webbing",[(s*96,214,-100),(s*100,135,-110),(s*103,60,-91),(s*95,30,-67)],34,6,(1,0,0))

section = group("Torn")
belt("Webbing",[(96,214,-100),(128,183,-99),(144,134,-66),(154,113,-32)],34,6,(0,0,1))
belt("Webbing",[(95,30,-67),(146,12,-60),(171,4,-19),(184,5,18),(195,23,47),
                (211,25,76),(218,6,104),(218,4,126),(202,4,165)],34,5,(1,0,0))
cord("BrassDark",[(188,29,68),(229,29,60),(229,32,69),(189,32,78)],2.3,True)
for i in range(12):
    x=187+i*2.7
    cord("Webbing" if i%3 else "Stitch",[(x+2,5,157+i),(x,4,166+i),(x-6,3+i%4,180+7*math.sin(5*i)+i)],.98)
    cord("Webbing",[(151,116,-48+i*2.7),(155,107,-43+i*2.7),(158,91+8*math.sin(i),-36+i*2.7)],1.05)


triangles=0
for (collection,material),(vertices,faces) in parts.items():
    data = bpy.data.meshes.new(material)
    data.from_pydata(vertices,[],faces)
    bm=bmesh.new()
    bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(data)
    bm.free()
    data.update()
    uv=data.uv_layers.new(name="Grain")
    for face in data.polygons:
        axis=max(range(3),key=lambda j:abs(face.normal[j]))
        for i in face.loop_indices:
            p=data.vertices[data.loops[i].vertex_index].co
            uv.data[i].uv=(p[(axis+1)%3]*5,p[(axis+2)%3]*5)
        triangles+=len(face.vertices)-2
    data.materials.append(materials[material])
    obj=bpy.data.objects.new(material+"__"+collection.name,data)
    collection.objects.link(obj)
print("SchoolSatchel",triangles,"triangles")
assert triangles<12000
bpy.ops.export_scene.fbx(filepath=str(output/"SchoolSatchel.fbx"),axis_forward="-Z",axis_up="Y",
                         apply_unit_scale=True,mesh_smooth_type="FACE",bake_anim=False)
for obj in bpy.data.collections["Intact"].objects:
    obj.hide_set(True)
    obj.hide_render=True
bpy.ops.wm.save_as_mainfile(filepath=str(Path(__file__).with_suffix(".blend")),compress=True)
