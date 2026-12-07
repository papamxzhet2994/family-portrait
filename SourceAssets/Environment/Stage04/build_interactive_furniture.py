"""Export open toy chest and album, using the existing furniture atlas and pivots."""
from math import cos, radians, sin
from pathlib import Path
import sys
import bpy

HERE = Path(__file__).resolve().parent
sys.path.insert(0,str(HERE))
from build_interior import Prop

ROOT = HERE.parents[2]
RESOURCES = ROOT / "Assets/_Game/Resources"


def open_chest():
    m = Prop()
    m.box((0,.062,0),(.86,.114,.49),"Sage",.026)
    for x in (-.403,.403):
        m.box((x,.246,0),(.059,.382,.490),"Sage",.014)
    for z in (-.228,.228):
        m.box((0,.245,z),(.803,.378,.051),"Sage",.014)
    for x in (-.30,.30):
        m.box((x,.26,-.252),(.068,.43,.022),"Edge")
    m.handle((0,.395,-.273),.14,"Rust")
    # Keep the worn toys visible inside the open cavity.
    m.box((-.192,.141,-.043),(.136,.072,.126),"YellowToy",.012)
    m.box((.126,.146,.094),(.117,.081,.109),"Maroon",.008)
    m.ellipsoid((.203,.163,-.063),(.082,.068,.071),"GreenToy",sides=8,bands=4)
    m.rod((-.041,.116,-.076),(.072,.170,.043),.016,"Pine",sides=6)
    for x in (-.281,.281):
        m.box((x,.426,.205),(.080,.041,.070),"Rust",.008)
    first = len(m.points)
    m.box((0,.454,-.018),(.89,.064,.52),"Pine",.025)
    m.box((0,.421,-.025),(.807,.018,.446),"Oak",.012)
    m.box((0,.452,-.274),(.095,.060,.038),"Rust",.004)
    angle = radians(64)
    for i in range(first,len(m.points)):
        bx,bz,by=m.points[i]
        y,z=by-.446,-bz-.228
        m.points[i]=(bx,-(.228 + y*sin(angle) + z*cos(angle)),.446 + y*cos(angle)-z*sin(angle))
    return m


def open_album():
    m = Prop()
    m.box((0,.010,0),(.49,.019,.283),"BrownCloth",.009)
    m.box((0,.024,0),(.021,.028,.271),"DarkOak",.006)
    for x in (-.119,.119):
        m.box((x,.029,0),(.221,.022,.259),"Paper",.004)
        m.cloth((x,.046,-.003),.219,.254,"Paper",lambda u,v: sin(u*3.14159)*.004,(5,4))
    m.box((.115,.051,-.002),(.173,.006,.113),"FamilyB",.002)
    m.box((-.115,.050,.003),(.158,.005,.107),"FamilyA",.002)
    for x in (.035,.189):
        for z in (-.051,.045):
            m.box((x,.054,z),(.022,.005,.024),"Cardboard",.002)
    m.box((-.122,.052,-.066),(.097,.005,.016),"Book",.001)
    m.box((.077,.052,-.094),(.068,.005,.010),"Book",.001)
    return m


def piggy_bank(broken=False):
    m = Prop()
    m.pegs(.42,.34,.43,"DarkOak",.024)
    m.box((0,.435,0),(.49,.063,.409),"Pine",.014)
    if broken:
        for i in range(10):
            a=i*2.399
            r=.055+(i%5)*.045
            x,z=cos(a)*r,sin(a)*r
            m.slab([(x-.055,.487),(x+.011,.506),(x+.048,.477),(x-.025,.468)],
                   z,.021,"Maroon" if i%2 else "Ivory")
        return m

    m.ellipsoid((-.025,.629,0),(.224,.137,.129),"Maroon",sides=12,bands=6)
    m.ellipsoid((.167,.646,0),(.121,.108,.107),"Maroon",sides=10,bands=6)
    m.ellipsoid((.258,.629,0),(.068,.056,.073),"Pillow",sides=10,bands=4)
    for z in (-.032,.032):
        m.ellipsoid((.312,.631,z),(.009,.013,.012),"DarkOak",sides=6,bands=3)
    for z in (-.069,.069):
        m.slab([(.115,.716),(.141,.805),(.19,.769),(.202,.715)],z,.026,"Maroon")
        m.ellipsoid((.212,.677,z*1.49),(.013,.015,.013),"Black",sides=7,bands=3)
    for x in (-.146,.092):
        for z in (-.079,.079):
            m.lathe(x,z,[(.470,.031),(.486,.038),(.546,.039),(.566,.033)],"Maroon",8)
    m.box((-.056,.763,0),(.120,.007,.029),"DarkOak",.005)
    m.loop((-.247,.656,0),(.042,.039),.009,"Maroon",plane="xy",angle=(.10,5.08),segments=9)
    return m


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system="METRIC"
    household=bpy.data.materials.new("Childhood Household")
    household.use_nodes=True
    atlas=ROOT/"Assets/_Game/Art/Environment/Childhood/Textures/Household.png"
    if atlas.is_file():
        texture=household.node_tree.nodes.new("ShaderNodeTexImage")
        texture.image=bpy.data.images.load(str(atlas))
        texture.interpolation="Closest"
        household.node_tree.links.new(texture.outputs["Color"],
            household.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    for name,builder in (("ToyTrunkOpen",open_chest),("FamilyAlbumOpen",open_album),
                         ("ChildhoodPiggyBank",piggy_bank),
                         ("ChildhoodPiggyBankBroken",lambda:piggy_bank(True))):
        obj=builder().finish(name,{"Household":household})
        bpy.context.scene.collection.objects.link(obj)
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active=obj
        bpy.ops.export_scene.fbx(filepath=str(RESOURCES/(name+".fbx")),use_selection=True,
            object_types={"MESH"},axis_forward="-Z",axis_up="Y",apply_unit_scale=True,
            apply_scale_options="FBX_SCALE_UNITS",bake_anim=False,mesh_smooth_type="OFF")


if __name__=="__main__":
    build()
