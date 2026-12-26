"""Family Portrait: apartment vignettes. Main visual reference: Little Nightmares. Run in Blender background mode."""
from csv import writer
from math import cos, sin, tau
from pathlib import Path
import sys
import uuid

import bpy

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from build_interior import Prop

ROOT = HERE.parents[2]
ART = ROOT / "Assets/_Game/Art/Environment/Stage04"


def theatre():
    p = Prop()
    p.box((0,.070,0),(1.72,.14,.67),"DarkOak")
    p.box((0,.38,.15),(1.55,.50,.30),"Oak")
    p.box((0,.58,-.06),(1.54,.065,.51),"Edge")
    p.box((0,1.02,.29),(1.57,.96,.08),"Black")
    for x in (-.77,.77):
        p.box((x,.99,-.14),(.115,.99,.36),"DarkOak")
        for i in range(6):
            dx = .039*i
            p.box((x*(.79/.77)-dx*(1 if x>0 else -1),1.027-.02*i,-.107+.017*i),
                  (.055,.89-.025*i,.087),"Maroon" if i%2 else "BrownCloth",.012)
        p.handle((x*.63,.34,-.009),.092)
    p.box((0,1.52,-.04),(1.70,.15,.57),"Oak")
    p.box((0,1.515,-.332),(1.23,.084,.014),"Rug",.003)
    for i in range(9):
        x=(i-4)*.154
        p.box((x,1.418,-.284),(.082,.045,.04),"Brass",.005)
    for x,y,t in [(-.54,.74,"DrawingA"),(.46,.79,"DrawingB"),(.29,1.19,"Poster")]:
        p.box((x,y,.238),(.24,.23,.018),t,.002)
    p.slab(((-.47,.60),(-.30,.72),(-.24,.68),(-.12,.60)),.139,.035,"Pine")
    p.slab(((.20,.61),(.27,.75),(.34,.71),(.40,.81),(.53,.61)),.09,.028,"Black")
    return p


def puppets():
    p=Prop()
    p.box((0,.013,0),(.68,.026,.29),"DarkOak",.006)
    p.box((0,.083,.045),(.63,.128,.045),"Oak")
    for x,y,t in [(-.21,.36,"Maroon"),(.17,.28,"Sage")]:
        p.rod((x,0,.052),(x+.027,y,.036),.009,"Pine",sides=6)
        p.ellipsoid((x,y*.62,0),(.13,.15,.067),t,8,4)
        p.ellipsoid((x,y*.88,-.012),(.108,.113,.087),"Pillow",8,5)
        for side in (-1,1):
            t0=(x+side*.05,y*.68,0)
            p.rod(t0,(x+side*.104,y*.60,-.009),.014,t,end=.018,sides=6)
            p.box((x+side*.022,y*.89,-.053),(.012,.017,.011),"Black",.002)
        p.box((x,y*.80,-.055),(.033,.010,.008),"Maroon",.001)
    return p


def editing_console():
    p=Prop()
    for x in (-.52,.52):
        for z in (-.205,.205):
            p.rod((x,0,z),(x*.95,.68,z*.92),.033,"Rust",.022,7)
        p.box((x,.27,0),(.057,.053,.49),"DarkOak")
    p.box((0,.68,0),(1.22,.11,.58),"DarkOak")
    p.box((0,.81,.031),(1.15,.22,.48),"Oak",.026)
    p.box((0,.814,-.221),(1.081,.162,.024),"Bakelite",.011)
    for x in (-.292,.292):
        p.box((x,.823,-.238),(.445,.098,.019),"Black",.005)
        p.box((x,.830,-.252),(.268,.048,.009),"Glass",.002)
        for j in (-1,1):
            p.rod((x+j*.05,.829,-.253),(x+j*.05,.829,-.260),.016,"Brass",sides=10)
        for j in range(4):
            p.box((x+(j-1.5)*.064,.760,-.239),(.048,.014,.025),"Ivory" if j<3 else "Maroon",.002)
    p.box((0,.851,-.241),(.027,.026,.012),"GreenToy",.002)
    for i in range(10):
        p.box(((i-4.5)*.071,.902,.135),(.040,.024,.10),"Speaker",.003)
    return p


def tapes():
    p=Prop()
    for i in range(5):
        x=(i-2)*.076
        height=.222+(i%3)*.016
        p.box((x,height*.5,0),(.069,height,.279),"Black",.006)
        p.box((x,height*.62,-.143),(.054,height*.43,.011),
              ["Maroon","Pillow","Paper","BlueToy","Tape"][i],.002)
        p.box((x,height*.62,-.152),(.041,.007,.004),"DarkOak",.001)
        p.box((x,height+.002,.005),(.047,.004,.119),"Paper",.001)
    p.box((.048,.020,-.226),(.205,.04,.113),"Bakelite",.004)
    p.box((.048,.044,-.226),(.122,.013,.047),"FamilyB",.002)
    return p


def projector():
    p=Prop()
    for x in (-.29,.29):
        for z in (-.21,.21):
            p.rod((x,.07,z),(x,.73,z),.026,"Rust",sides=8)
            p.rod((x-.031,.043,z),(x+.032,.043,z),.043,"Black",sides=9)
    p.box((0,.22,0),(.69,.055,.51),"DarkOak")
    p.box((-.108,.248,.01),(.42,.033,.32),"Book")
    p.box((0,.72,0),(.69,.086,.51),"Oak")
    p.box((0,.842,0),(.50,.161,.37),"Bakelite",.032)
    p.box((0,.953,.03),(.35,.063,.27),"Black")
    for i in range(8):
        p.box((-.135+i*.038,.993,.023),(.012,.026,.201),"Speaker",.002)
    # Lens points away from the player, towards the screen.
    for a,b,r,t in [(.15,.239,.083,"Speaker"),(.239,.263,.093,"DarkOak"),
                    (.263,.272,.066,"Brass"),(.272,.278,.050,"Glass")]:
        p.rod((.12,.848,a),(.12,.848,b),r,t,sides=12)
    p.box((-.155,.837,-.188),(.094,.034,.022),"Black",.006)
    p.box((-.155,.836,-.202),(.024,.016,.010),"Maroon",.003)
    return p


def screen():
    p=Prop()
    p.rod((0,.11,.08),(0,1.89,.08),.024,"Rust")
    for i in range(3):
        a=i*tau/3 + .5
        p.rod((0,.30,.08),(.30*cos(a),.024,.08+.29*sin(a)),.022,"DarkOak",.017,7)
    p.box((0,1.29,.018),(1.376,.929,.035),"Lining",.006)
    p.box((0,1.29,-.006),(1.276,.817,.021),"Pillow",.002)
    p.panel((0,1.29,-.023),(.82,.47),"Stage04FamilyPrint")
    for x,y in [(-.37,1.535),(.37,1.535),(-.37,1.045),(.37,1.045)]:
        p.box((x,y,-.028),(.085,.037,.008),"Tape",.001)
    p.rod((-.73,1.758,.012),(.73,1.758,.012),.041,"Bakelite",sides=10)
    p.rod((-.69,.835,.012),(.69,.835,.012),.016,"DarkOak",sides=8)
    return p


MODELS = [
    ("Toys","PuppetBooth","Furniture",theatre),
    ("Toys","HandmadeMarionettes","Narrative",puppets),
    ("Electronics","TapeEditingConsole","Furniture",editing_console),
    ("Electronics","RecordedFamilyTapes","Narrative",tapes),
    ("Electronics","SlideProjectorCart","Furniture",projector),
    ("Decoration","FamilySlideScreen","Furniture",screen),
]


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.preferences.filepaths.save_version = 0
    mat=bpy.data.materials.new("Childhood Household")
    mat.use_nodes=True
    nodes=mat.node_tree.nodes
    principal=nodes.get("Principled BSDF")
    principal.inputs["Roughness"].default_value=.83
    texture=nodes.new("ShaderNodeTexImage")
    texture.interpolation="Closest"
    texture.image=bpy.data.images.load(str(ART.parent/"Childhood/Textures/Household.png"))
    texture.image.pack()
    mat.node_tree.links.new(texture.outputs["Color"],principal.inputs["Base Color"])
    meta=(ART/"Electronics/PleatedFloorLamp.fbx.meta").read_text()
    photo_template=(ART/"Decoration/MountedFamilyPhoto.fbx.meta").read_text()
    photo=bpy.data.materials.new("Childhood Stage04FamilyPrint")
    photo.use_nodes=True
    photo_texture=photo.node_tree.nodes.new("ShaderNodeTexImage")
    photo_texture.image=bpy.data.images.load(str(ART.parents[1]/"Textures/V4 Family Print.jpg"))
    photo_texture.image.pack()
    photo_texture.interpolation="Closest"
    photo_principled=photo.node_tree.nodes.get("Principled BSDF")
    photo_principled.inputs["Roughness"].default_value=.9
    photo.node_tree.links.new(photo_texture.outputs["Color"],photo_principled.inputs["Base Color"])
    rows=[]
    for i,(category,name,purpose,make) in enumerate(MODELS):
        mesh=make()
        obj=mesh.finish(name,{"Household":mat,"Stage04FamilyPrint":photo})
        bpy.context.scene.collection.objects.link(obj)
        bpy.context.view_layer.objects.active=obj
        obj.select_set(True)
        path=ART/category/(name+".fbx")
        bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={"MESH"},
            axis_forward="-Z",axis_up="Y",apply_unit_scale=True,apply_scale_options="FBX_SCALE_UNITS",
            bake_anim=False,mesh_smooth_type="OFF")
        obj.select_set(False)
        obj.location=((i//2)*3,(i%2)*2.7,0)
        coordinates=[list(v) for v in zip(*mesh.points)]
        dimensions=[round(max(values)-min(values),3) for values in coordinates]
        rows.append((category,name,purpose,dimensions[0],dimensions[2],dimensions[1],len(mesh.faces)))
        meta_path=path.with_suffix(".fbx.meta")
        if not meta_path.exists():
            guid=uuid.uuid5(uuid.NAMESPACE_URL,"family-portrait/room-stories/"+name).hex
            template = photo_template if name == "FamilySlideScreen" else meta
            meta_path.write_text("\n".join(line.rstrip() for line in
                template.replace(template.splitlines()[1].split()[1], guid, 1).splitlines())+"\n")
        print("MODEL",name,rows[-1],obj.data.name)
    bpy.ops.wm.save_as_mainfile(filepath=str(HERE/"RoomStories.blend"))
    csv=ART/"CatalogRoomStories.csv"
    with csv.open("w",newline="",encoding="utf-8") as f:
        out=writer(f,lineterminator="\n")
        out.writerow(("category","model","purpose","width_m","height_m","depth_m","faces"))
        out.writerows(rows)
    csv.with_suffix(".csv.meta").write_text(
        "fileFormatVersion: 2\nguid: 96bf495b737d41489eaafea624c5554f\nTextScriptImporter:\n"+
        "  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n")


if __name__=="__main__":
    main()
