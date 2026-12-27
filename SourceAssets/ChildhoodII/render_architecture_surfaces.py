"""Blender material corner comparison using actual committed old maps and regenerated current maps.

Usage: blender -b --python SourceAssets/ChildhoodII/render_architecture_surfaces.py -- /tmp/output
Result is a material/lighting proof, not an actual Unity gameplay capture.
"""
from pathlib import Path
import bpy, sys, re, subprocess
from mathutils import Vector

P=Path(__file__).resolve().parents[2]
ROOT=P/"Assets/_Game/Floors/ChildhoodII"
OUT=Path(sys.argv[sys.argv.index("--")+1])
OUT.mkdir(parents=True,exist_ok=True)
BASE="e42c3d5"
bpy.ops.object.select_all(action="SELECT");bpy.ops.object.delete(use_global=False)
scene=bpy.context.scene
scene.render.engine='CYCLES';scene.cycles.samples=36
scene.cycles.use_denoising=False
scene.render.resolution_x=720;scene.render.resolution_y=480;scene.render.resolution_percentage=100
scene.world.color=(.12,.12,.12)
scene.view_settings.view_transform="AgX"

def mesh(n,verts,uvs):
    m=bpy.data.meshes.new(n);m.from_pydata(verts,[],[(0,1,2,3)]);m.update()
    uv=m.uv_layers.new(name="Material scale preview")
    for l in m.loops:uv.data[l.index].uv=uvs[l.vertex_index]
    o=bpy.data.objects.new(n,m);scene.collection.objects.link(o);return o

def material(name,folder,new):
    fp=ROOT/folder/(name+".mat")
    s=fp.read_text()
    tint=tuple(float(i) for i in re.search(r"_BaseColor: \{r: ([^,]+), g: ([^,]+), b: ([^,]+),",s).groups())
    mat=bpy.data.materials.new(name+(" PBR" if new else " original"));mat.use_nodes=True
    nd=mat.node_tree.nodes;li=mat.node_tree.links;p=nd.get("Principled BSDF")
    def tex(path,nc=False):
        o=nd.new("ShaderNodeTexImage");o.image=bpy.data.images.load(str(path),check_existing=True)
        if nc:o.image.colorspace_settings.name="Non-Color"
        o.interpolation="Linear" if new else "Closest"
        return o
    fn=ROOT/folder/(name+".png")
    if not new:
        dest=OUT/(name+" original.png")
        dest.write_bytes(subprocess.check_output(["git","show",BASE+":"+str(fn.relative_to(P))],cwd=P));fn=dest
    color=tex(fn);multiply=nd.new("ShaderNodeMixRGB");multiply.blend_type="MULTIPLY";multiply.inputs[0].default_value=1
    li.new(color.outputs["Color"],multiply.inputs[1]);multiply.inputs[2].default_value=(*tint,1)
    li.new(multiply.outputs["Color"],p.inputs["Base Color"]);p.inputs["Roughness"].default_value=.88
    if new:
        normal=tex(ROOT/folder/(name+" Normal.png"),True);node=nd.new("ShaderNodeNormalMap")
        li.new(normal.outputs["Color"],node.inputs["Color"]);li.new(node.outputs["Normal"],p.inputs["Normal"])
        packed=tex(ROOT/folder/(name+" Smoothness.png"),True);inv=nd.new("ShaderNodeMath");inv.operation="SUBTRACT";inv.inputs[0].default_value=1
        li.new(packed.outputs["Alpha"],inv.inputs[1]);li.new(inv.outputs[0],p.inputs["Roughness"])
    return mat

floor=mesh("Floor plane (two repeat units)",[(-2,-1.7,0),(2,-1.7,0),(2,1.7,0),(-2,1.7,0)],[(0,0),(2,0),(2,2),(0,2)])
wall=mesh("Rear wall (two repeat units)",[(-2,1.7,0),(2,1.7,0),(2,1.7,2.4),(-2,1.7,2.4)],[(0,0),(2,0),(2,1.2),(0,1.2)])
wall2=mesh("Side wall",[(2,1.7,0),(2,-1.7,0),(2,-1.7,2.4),(2,1.7,2.4)],[(0,0),(1.7,0),(1.7,1.2),(0,1.2)])
def light(n,pos,target,power,col,size):
    data=bpy.data.lights.new(n,'AREA');data.energy=power;data.color=col;data.size=size
    o=bpy.data.objects.new(n,data);scene.collection.objects.link(o);o.location=pos;o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
light("Cold high window",(-3,-.6,4),(0,.3,.2),670,(.74,.84,1),3.1)
light("Soft room light",(0,0,3.8),(0,1,0),280,(1,.88,.73),3)
light("Low grazing edge",(-2,-2,.7),(0,1.3,1),100,(.86,.94,1),2)
cd=bpy.data.cameras.new("Material comparison camera")
cam=bpy.data.objects.new("Camera",cd);scene.collection.objects.link(cam);scene.camera=cam
cam.location=(-5.4,-7.4,6.6);cam.rotation_euler=(Vector((0,.24,.70))-cam.location).to_track_quat('-Z','Y').to_euler();cd.type='ORTHO';cd.ortho_scale=6.7
for i,(f,w) in enumerate([
    (("Materials","Watermarked parquet"),("Materials","Torn silver wallpaper")),
    (("RoomSurfaces","Cracked linoleum"),("RoomSurfaces","Wet hallway plaster")),
    (("RoomSurfaces","Soap stained mosaic"),("RoomSurfaces","Discoloured bath tile"))
]):
    for new in (False,True):
        fm=material(f[1],f[0],new);wm=material(w[1],w[0],new)
        for obj,mat in ((floor,fm),(wall,wm),(wall2,wm)):
            obj.data.materials.clear();obj.data.materials.append(mat)
        scene.render.filepath=str(OUT/(str(i)+("-after.png" if new else "-before.png")))
        bpy.ops.render.render(write_still=True)
