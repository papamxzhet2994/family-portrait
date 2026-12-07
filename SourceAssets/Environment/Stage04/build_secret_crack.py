"""Bake the editable, non-emissive seam used on hidden CHILDHOOD I door panels."""
from math import hypot
from pathlib import Path
import sys
import bpy

HERE = Path(__file__).resolve().parent
sys.path.insert(0,str(HERE))
from build_interior import Prop

ROOT = HERE.parents[2]
NAME = "ChildhoodWallCrack"
preview_atlas = ROOT / "Assets/_Game/Art/Environment/Childhood/Textures/Household.png"


def strip(mesh, path, width, material, depth):
    for (x,y),(u,v) in zip(path,path[1:]):
        length = hypot(u-x,v-y)
        nx,ny = (y-v)*width/length,(u-x)*width/length
        mesh.face([(x+nx,y+ny,depth),(x-nx,y-ny,depth),
                   (u-nx*.61,v-ny*.61,depth),(u+nx*.61,v+ny*.61,depth)],material)


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system="METRIC"
    household=bpy.data.materials.new("Childhood Household")
    household.use_nodes=True
    if preview_atlas.is_file():
        texture=household.node_tree.nodes.new("ShaderNodeTexImage")
        texture.image=bpy.data.images.load(str(preview_atlas))
        texture.interpolation="Closest"
        household.node_tree.links.new(texture.outputs["Color"],
            household.node_tree.nodes["Principled BSDF"].inputs["Base Color"])

    crack=Prop()
    trunk=[(-.092,1.50),(-.081,1.31),(-.156,1.22),(-.096,1.11),(-.12,1.04),
           (-.05,.945),(-.073,.817),(.039,.741),(.066,.599),(.145,.461),(.125,.323),(.173,.21)]
    strip(crack,trunk,.020,"Plaster",.011)
    strip(crack,trunk,.011,"DarkOak",.006)
    branches=[
        [(-.096,1.11),(.008,1.08),(.092,1.15),(.179,1.112),(.251,1.159)],
        [(-.05,.945),(.073,.922),(.154,.980),(.283,.956)],
        [(-.073,.817),(-.153,.789),(-.206,.842),(-.298,.829)],
        [(.066,.599),(.153,.607),(.216,.538),(.299,.526)],
        [(.145,.461),(.097,.478),(-.015,.425),(-.121,.464)],
    ]
    for path in branches:
        strip(crack,path,.014,"Plaster",.012)
        strip(crack,path,.006,"DarkOak",.006)
    for x,y,size in ((-.17,1.28,.035),(-.21,1.04,.027),(.134,1.004,.042),(.095,.58,.033),(.17,.39,.042),(-.09,.77,.038)):
        crack.face([(x,y+size,.011),(x-size,y,.011),(x+size*.7,y-size*.4,.011)],"Plaster")
    # Double-sided with a narrow separation so backface culling never hides the clue.
    for i,face in enumerate(tuple(crack.faces)):
        start = len(crack.points)
        for vertex in reversed(face):
            x,y,z = crack.points[vertex]
            crack.points.append((x,y-.001,z))
        crack.faces.append(tuple(range(start, start+len(face))))
        crack.tiles.append(crack.tiles[i])
        crack.coords.append(crack.coords[i][::-1])

    obj=crack.finish(NAME,{"Household":household})
    bpy.context.scene.collection.objects.link(obj)
    bpy.context.view_layer.objects.active=obj
    obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(ROOT/"Assets/_Game/Resources"/(NAME+".fbx")),
        use_selection=True,object_types={"MESH"},axis_forward="-Z",axis_up="Y",
        apply_unit_scale=True,apply_scale_options="FBX_SCALE_UNITS",bake_anim=False,mesh_smooth_type="OFF")


if __name__=="__main__":
    build()
