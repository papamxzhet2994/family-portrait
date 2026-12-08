"""Original FAMILY PORTRAIT active pickups. Blender 4.3+; run from repository root:

    blender --background --python SourceAssets/Stage02/ActiveItems/build_active_item_art.py

Named geometry, URP material remaps, and transparent square icons are generated
without external assets. Edit the constructors below, or the FBX in Blender.
"""
from pathlib import Path
import math
import random
import uuid
import re
import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "Assets/_Game/Resources/ActiveItems"
PALETTE = {
    "Coal": ("29272a", .06, 0), "DustyMetal": ("767878", .22, .45),
    "Paper": ("d6b88c", .14, 0), "BurntRed": ("a94e46", .16, 0),
    "DeepRed": ("60282e", .10, 0), "Rust": ("89593b", .18, 0),
    "Brass": ("c09954", .24, .28), "Mustard": ("bc8543", .17, 0),
    "Indigo": ("52667a", .18, 0), "NightBlue": ("35494c", .09, 0),
    "Moss": ("7b8552", .13, 0), "Sage": ("9aab84", .17, 0),
    "Ivory": ("efd4ab", .17, 0), "Lilac": ("9b8e9c", .13, 0),
    "Walnut": ("634137", .09, 0), "BlueThread": ("718188", .10, 0),
}
MATS = {}
rng = random.Random(526)


def guid(key):
    return uuid.uuid5(uuid.NAMESPACE_URL, f"family-portrait/active-item-art/{key}").hex


def linear(hexcolor):
    values = [int(hexcolor[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in values]


def mats():
    for key, (rgb, rough, metallic) in PALETTE.items():
        name = f"FPActive_{key}"
        mat = bpy.data.materials.new(name)
        mat.diffuse_color = (*linear(rgb), 1)
        mat.use_nodes = True
        node = mat.node_tree.nodes.get("Principled BSDF")
        node.inputs["Base Color"].default_value = mat.diffuse_color
        node.inputs["Roughness"].default_value = 1 - rough
        node.inputs["Metallic"].default_value = metallic
        MATS[key] = mat


def assign(obj, name, color):
    obj.name = name
    obj.data.materials.append(MATS[color])
    return obj


def box(name, loc, dims, color, bevel=.018, yaw=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    ob = bpy.context.object
    ob.dimensions = dims
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel:
        mod = ob.modifiers.new("Pressed edges", "BEVEL")
        mod.width = min(bevel, min(dims) * .40)
        mod.segments = 1
        bpy.ops.object.modifier_apply(modifier=mod.name)
    ob.rotation_euler.z = yaw
    return assign(ob, name, color)


def disc(name, loc, radius, depth, color, count=12, axis=(0, 0, 1), inner=None):
    if inner is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=count, radius=radius, depth=depth, location=loc)
        ob = bpy.context.object
    else:
        verts = []
        for z in (-depth / 2, depth / 2):
            for r in (radius, inner):
                verts.extend((r*math.cos(2*math.pi*i/count), r*math.sin(2*math.pi*i/count), z) for i in range(count))
        faces = []
        for i in range(count):
            j = (i + 1) % count
            faces += [(i,j,j+2*count,i+2*count),(i+count,i+3*count,j+3*count,j+count),
                      (i+2*count,j+2*count,j+3*count,i+3*count),(i,i+count,j+count,j)]
        ob = make_mesh(name, verts, faces, loc)
    ob.rotation_euler = Vector(axis).to_track_quat("Z", "Y").to_euler()
    return assign(ob, name, color)


def make_mesh(name, vertices, faces, loc=(0, 0, 0)):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.validate()
    mesh.update()
    ob = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(ob)
    ob.location = loc
    return ob


def wire(name, points, rad, color):
    c = bpy.data.curves.new(name, "CURVE")
    c.dimensions = '3D'
    c.resolution_u = 1
    c.bevel_depth = rad
    c.bevel_resolution = 0
    c.use_fill_caps = True
    s = c.splines.new('POLY')
    s.points.add(len(points)-1)
    for p, xyz in zip(s.points, points):
        p.co = (*xyz, 1)
    ob = bpy.data.objects.new(name, c)
    bpy.context.collection.objects.link(ob)
    return assign(ob, name, color)


def mark(name, x, y, z, size=.023, color="DustyMetal"):
    disc(name, (x, y, z), size, .014, color, 8)
    box("Slot", (x, y, z+.0075), (size*1.35, size*.29, .003), "Coal", 0, rng.uniform(-1.5, 1.5))


def scraps(name, x1, x2, y1, y2, z, color, total):
    for i in range(total):
        x, y = rng.uniform(x1,x2), rng.uniform(y1,y2)
        box(name, (x,y,z), (rng.uniform(.014,.052),rng.uniform(.008,.015),.0025),color,0,rng.uniform(-2.8,2.8))


def panic():
    box("Cast garage control", (0,0,.13), (.79,.72,.26), "Coal", .045)
    box("Steel faceplate", (0,0,.255), (.73,.66,.055), "DustyMetal", .027)
    box("Enamel label", (0,-.243,.29), (.31,.10,.018), "Paper", .014)
    disc("Rubber seal", (0,.055,.301), .246,.061,"Coal", 16)
    disc("Red mushroom head", (0,.055,.44), .221,.125,"BurntRed", 14)
    disc("Dark lower ring", (0,.055,.369), .171,.060,"DeepRed", 14)
    disc("Sun-faded cap", (0,.055,.507), .189,.022,"DeepRed", 14)
    wire("Warning slash", [(-.08,.04,.522),(-.012,.11,.522),(-.033,.061,.522),(.07,.105,.522)], .015, "Ivory")
    for x in (-.297,.297):
        for y in (-.246,.246):
            mark("Screw", x,y,.29)
    scraps("Oxidized nicks", -.135,.13,-.274,-.225,.302,"Rust",7)


def megaphone():
    sections = [(-.39,.101,.06), (-.18,.119,.078), (.08,.193,.165), (.34,.323,.282), (.381,.304,.278)]
    verts = []
    for x, ro, ri in sections:
        for r in (ro,ri):
            verts.extend((x, r*math.cos(2*math.pi*i/14), .34+r*math.sin(2*math.pi*i/14)) for i in range(14))
    faces = []
    n = 14
    for level in range(len(sections)-1):
        a,b = level*2*n, (level+1)*2*n
        for i in range(n):
            j = (i+1)%n
            faces.extend(((a+i,a+j,b+j,b+i),(a+n+i,b+n+i,b+n+j,a+n+j)))
    for offset in (0, (len(sections)-1)*2*n):
        for i in range(n):
            j = (i+1)%n
            face = (offset+i, offset+n+i, offset+n+j,offset+j)
            faces.append(face if offset == 0 else face[::-1])
    ob = assign(make_mesh("Dented horn flare", verts, faces), "Dented horn flare", "Ivory")
    ob.data.materials.append(MATS["Rust"])
    for i, poly in enumerate(ob.data.polygons):
        poly.material_index = 1 if i < 2*(len(sections)-1)*n and i%2 else 0
    disc("Red bell casing", (.352,0,.34), .327,.070,"BurntRed", 14,(1,0,0), .274)
    disc("Horn transducer", (-.385,0,.34), .112,.143,"Coal", 10,(1,0,0))
    grip = box("Tilted pistol grip", (-.254,-.051,.16), (.139,.165,.32), "NightBlue", .022)
    grip.rotation_euler.y = -.30
    box("Trigger", (-.156,-.051,.231), (.110,.068,.068), "BurntRed", .014)
    wire("Loose field repair cable", [(-.41,.03,.35),(-.521,.097,.275),(-.537,.165,.158),(-.471,.215,.08),(-.371,.197,.041),(-.310,.097,.039)], .024, "Coal")
    wire("Crack through bell", [(.379,-.272,.475),(.335,-.259,.493),(.283,-.219,.473),(.237,-.218,.453)], .013, "Coal")
    box("Grey repair tape", (-.195,0.102,.378), (.14,.027,.077), "DustyMetal", .012, .16)


def cassette():
    box("Smoke-grey tape shell", (0,0,.105), (.92,.628,.20), "NightBlue", .038)
    box("Molded underside", (0,-.017,.020), (.861,.579,.035), "Coal", .023)
    box("Faded blue label", (0,.059,.212), (.827,.441,.019), "Indigo", .020)
    box("Top paper strip", (0,.215,.225), (.67,.060,.009), "Paper", .008)
    box("Tape window", (0,.043,.228), (.566,.199,.021), "Coal", .015)
    for x in (-.174,.174):
        disc("Tape spindle", (x,.044,.243), .084,.029,"Ivory", 12, inner=.038)
        for i in range(5):
            phi = i*math.tau/5
            box("Drive cog tooth", (x+math.cos(phi)*.046,.044+math.sin(phi)*.046,.258),(.033,.023,.013),"Paper",.002,phi)
    for x in (-.385,.385):
        for y in (-.228,.226):
            mark("Tape casing screw",x,y,.230,.018)
    box("Pressure port", (0,-.239,.216), (.49,.118,.023), "Coal", .018)
    pts = [(-.12,-.14,.238),(-.202,-.166,.239),(-.218,-.285,.244),(-.119,-.370,.187),(.036,-.372,.116),(.163,-.332,.073),(.183,-.277,.056)]
    wire("Spilled kinked tape", pts, .018, "Walnut")
    for x in (-.07,.062):
        ob = assign(make_mesh("Rewind chevron",[(x+.037,.183,.232),(x-.040,.202,.232),(x+.037,.226,.232)],[(0,1,2)]),"Rewind chevron","Brass")
    scraps("Old pencil scuffs", -.25,.28,.198,.235,.234,"Rust",6)


def silence():
    arc = [(0.402*math.cos(math.radians(i)), .338*math.sin(math.radians(i)),.17 + .023*math.sin(math.radians(i))) for i in range(20,165,10)]
    wire("Steel arch", arc, .036, "DustyMetal")
    wire("Insulated headband", arc[3:-3], .051, "Coal")
    for side in (-1,1):
        x = side*.322
        box("Hinged yoke", (x,.074,.172),(.096,.206,.139),"DustyMetal",.025,side*-.15)
        disc("Cork-lined cushion", (x,-.12,.154), .202,.234,"Coal",12)
        disc("Violet noise cup", (x,-.12,.279), .178,.102,"Lilac",12)
        disc("Felt inlay", (x,-.12,.334), .140,.018,"NightBlue",12)
        disc("Seal gasket", (x,-.12,.345), .120,.008,"Coal",12,inner=.10)
        mark("Inset pin",x,-.12,.357,.028,"Brass")
    wire("Grainy cut cable", [(.361,-.201,.13),(.448,-.287,.088),(.408,-.385,.066),(.278,-.388,.043),(.225,-.416,.032)], .018, "Coal")
    wire("Copper strands", [(.227,-.414,.033),(.196,-.451,.045)], .009,"Brass")


def blanket():
    folds = [
        (-.031,-.052,.068,.66,.62,.139,"Indigo",-.08),
        (.012,-.025,.16,.68,.59,.133,"BlueThread",.09),
        (-.015,.009,.246,.66,.54,.127,"Indigo",-.09),
    ]
    for x,y,z,w,h,d,c,a in folds:
        box("Slouching quilt fold", (x,y,z),(w,h,d),c,.068,a)
    top_z = .310
    for i in range(4):
        for j in range(3):
            x,y = -.202+i*.132,-.148+j*.132
            color = ("Lilac","NightBlue","BurntRed","BlueThread","Indigo","Paper")[(i+2*j)%6]
            box("Hand-sewn patch", (x,y,top_z),(.125,.121,.020),color,.016,rng.uniform(-.11,.11))
    for j in range(3):
        for i in range(13):
            box("Running stitch", (-.271+i*.043,-.208+j*.208,.328),(.019,.007,.006),"Ivory",0,rng.uniform(-.50,.50))
    box("Loose repaired tab", (-.354,-.116,.103),(.245,.159,.059),"DeepRed",.025,.41)
    wire("Loose embroidery tail",[(-.362,-.115,.159),(-.454,-.183,.154),(-.441,-.282,.083),(-.383,-.331,.057)],.011,"Paper")


def battery():
    disc("Black zinc cell", (0,0,.202), .181,.752,"Coal",14,(1,0,0))
    disc("Dirty mustard wrapper", (-.028,0,.202), .189,.504,"Mustard",14,(1,0,0))
    disc("Steel cap", (.321,0,.202), .187,.067,"DustyMetal",14,(1,0,0))
    disc("Corroded terminal", (.411,0,.202), .105,.116,"Brass",12,(1,0,0))
    disc("Negative plate", (-.388,0,.202), .162,.036,"DustyMetal",14,(1,0,0))
    disc("Skinny paper band", (-.231,0,.202), .191,.046,"Ivory",14,(1,0,0))
    disc("Skinny red band", (.224,0,.202), .191,.046,"DeepRed",14,(1,0,0))
    pts=[(.088,-.078,.386),(-.072,-.025,.399),(.027,-.004,.401),(-.102,.084,.373)]
    wire("Painted bolt mark",pts,.020,"Coal")
    wire("Positive mark",[(.336,-.051,.367),(.336,.051,.367)],.011,"Ivory")
    wire("Positive mark crossbar",[(.286,0,.392),(.371,0,.370)],.011,"Ivory")
    for i in range(8):
        theta = rng.uniform(-.9,.9)
        x = rng.uniform(.26,.35)
        disc("Electrolyte crust", (x, math.sin(theta)*.148,.213+math.cos(theta)*.170), rng.uniform(.012,.036), .016, "Sage", 6)


def photograph():
    outline=[(-.38,-.421,.048),(.24,-.407,.026),(.365,-.298,.091),(.364,.405,.055),(-.34,.413,.041),(-.384,-.122,.023)]
    verts = outline+[(x,y,z+.035) for x,y,z in outline]
    # Triangulated top preserves the bend and the curled lifted corner.
    faces=[(5,1,0),(5,2,1),(5,3,2),(5,4,3),(7,11,6),(8,11,7),(9,11,8),(10,11,9)]
    faces.extend((i,(i+1)%6,(i+1)%6+6,i+6) for i in range(6))
    ob=assign(make_mesh("Curled silver-gelatin print",verts,faces),"Curled silver-gelatin print","Paper")
    box("Brown matte emulsion", (-.013,.071,.089), (.62,.56,.018), "Rust", .009,.026)
    box("Backdrop shadow", (-.013,.161,.101), (.576,.340,.011), "Walnut", .005,.026)
    for x,y,rad,c,cloth in [(-.133,.181,.076,"Paper","NightBlue"),(.140,.172,.074,"Ivory","DeepRed"),(.015,.031,.053,"Brass","Indigo")]:
        box("Sepia figure silhouette", (x,y-.128,.115), (rad*2.85,.150,.018), cloth, .040)
        disc("Obscured face", (x,y,.122),rad,.019,c,10)
        wire("Blurred hairline", [(x-rad*.91,y+.009,.135),(x-rad*.44,y+rad*.84,.135),(x+rad*.62,y+rad*.67,.135)], .012, "Walnut")
    wire("Chemical crease", [(-.352,-.268,.091),(-.17,-.223,.116),(.037,-.26,.111),(.174,-.252,.103),(.281,-.280,.110)], .008,"Ivory")
    scraps("Faded written date",-.194,.196,-.326,-.296,.086,"Walnut",8)
    box("Peeling album tape", (.238,.352,.133), (.143,.141,.032), "Ivory", .019, -.45)


def speaker():
    box("Portable walnut cabinet", (0,0,.281), (.66,.54,.56), "Walnut", .051)
    box("Hard-rubber base", (0,0,.052), (.692,.57,.099), "Coal", .026)
    box("Top baffle", (0,-.004,.56), (.595,.484,.057), "NightBlue", .025)
    disc("Stamped loudspeaker frame", (0,.031,.595), .219,.035,"DustyMetal", 14,inner=.196)
    disc("Dark perforated cloth", (0,.031,.605), .198,.022,"Coal", 14)
    disc("Dented cone", (0,.031,.62), .154,.016,"Rust",14,inner=.063)
    disc("Buckled copper dust cap", (0,.031,.640), .076,.029,"Brass", 11)
    wire("Slashed cone and loose cloth",[(-.17,-.064,.64),(-.066,-.018,.649),(-.039,-.055,.660),(.024,-.027,.655),(.112,.101,.642),(.19,.132,.634)], .014,"Coal")
    for x in (-.25,.25):
        for y in (-.20,.188):
            mark("Steel baffle screw",x,y,.603)
    disc("Dull pilot lamp", (.198,-.178,.605), .032,.019,"BurntRed", 9)
    box("Coarse volume knob", (.083,-.18,.614), (.052,.057,.032), "Ivory", .009)
    wire("Frayed loudspeaker cable", [(.284,.186,.183),(.414,.285,.149),(.464,.233,.094),(.396,.121,.051),(.413,.021,.047),(.483,-.034,.058),(.531,-.015,.081)], .018,"Coal")
    wire("End copper",[(.530,-.017,.081),(.569,-.046,.091)],.009,"Brass")


def icon_render(ob, path):
    scene = bpy.context.scene
    points = [ob.matrix_world @ v.co for v in ob.data.vertices]
    center = sum(points, Vector()) / len(points)
    direction = Vector((.34, -1.35, 1.42) if ob.name == "broken-megaphone" else (.59, -.86, 1.68))
    cam = bpy.data.objects.new("Icon camera", bpy.data.cameras.new("Icon camera"))
    bpy.context.collection.objects.link(cam)
    cam.location = center + direction * 2.5
    cam.rotation_euler = (-direction).to_track_quat("-Z","Y").to_euler()
    cam.data.type = "ORTHO"
    bpy.context.view_layer.update()
    view = cam.matrix_world.inverted()
    projected = [view @ p for p in points]
    extent = [(min(p[a] for p in projected), max(p[a] for p in projected)) for a in range(2)]
    cam.location += cam.matrix_world.to_quaternion() @ Vector((sum(extent[0]) / 2, sum(extent[1]) / 2, 0))
    cam.data.ortho_scale = 1.13 * max(b-a for a,b in extent)
    scene.camera = cam
    scene.render.engine = 'BLENDER_WORKBENCH'
    shade = scene.display.shading
    shade.light = 'STUDIO'
    shade.studiolight_rotate_z = .42
    shade.color_type = 'MATERIAL'
    shade.show_shadows = True
    shade.show_cavity = True
    shade.cavity_type = 'BOTH'
    shade.curvature_ridge_factor = .8
    shade.curvature_valley_factor = .62
    shade.show_object_outline = True
    shade.object_outline_color = (.04,.02,.025)
    scene.display.render_aa = "16"
    scene.view_settings.view_transform = 'Standard'
    scene.render.resolution_x = scene.render.resolution_y = 192
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.film_transparent = True
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)


def import_template(rel):
    data = ROOT / rel
    if data.is_file():
        return data.read_text(encoding="utf-8")
    # Meta layout matches checked-in Unity import presets even in sparse worktrees.
    import subprocess
    return subprocess.check_output(["git","show",f"HEAD:{rel}"], cwd=ROOT, text=True)


FBX_META = import_template("Assets/_Game/Art/Stage02/BrokenMicrophone.fbx.meta")
PNG_META = import_template("Assets/_Game/Art/Models/ChildhoodRewards/SecondVoice-stamp.png.meta")
MAT = import_template("Assets/_Game/Art/Models/ChildhoodRewards/SecondVoice-Oxide.mat")


def write(path, content):
    path.write_text("\n".join(line.rstrip() for line in content.splitlines()) + "\n", encoding="utf-8")


def model_meta(path, material_keys):
    mappings = "\n".join(f"""  - first:
      type: UnityEngine:Material
      assembly: UnityEngine.CoreModule
      name: FPActive_{key}
    second: {{fileID: 2100000, guid: {guid(f'mat/{key}')}, type: 2}}""" for key in material_keys)
    meta = re.sub(r"^guid: [a-f0-9]+", f"guid: {guid(f'model/{path.stem}')}", FBX_META, count=1, flags=re.M)
    meta = re.sub(r"(?s)  externalObjects:\n.+?  materials:", f"  externalObjects:\n{mappings}\n  materials:", meta, count=1)
    meta = meta.replace("importAnimation: 1", "importAnimation: 0")
    write(path.with_suffix(".fbx.meta"), meta)


def write_material(key):
    rgb, smoothness, metallic = PALETTE[key]
    r,g,b = (int(rgb[i:i+2],16)/255 for i in (0,2,4))
    mat = MAT.replace("m_Name: SecondVoice-Oxide",f"m_Name: FPActive_{key}")
    mat = re.sub(r"_BaseColor: \{.+?\}",f"_BaseColor: {{r: {r:.6f}, g: {g:.6f}, b: {b:.6f}, a: 1}}",mat)
    mat = re.sub(r"_Color: \{.+?\}",f"_Color: {{r: {r:.6f}, g: {g:.6f}, b: {b:.6f}, a: 1}}",mat)
    mat = re.sub(r"_Smoothness: [0-9.]+",f"_Smoothness: {smoothness}",mat)
    mat = re.sub(r"_Metallic: [0-9.]+",f"_Metallic: {metallic}",mat)
    p = OUT / "Materials" / f"FPActive_{key}.mat"
    write(p, mat)
    write(p.with_suffix(".mat.meta"), f"""fileFormatVersion: 2
guid: {guid(f'mat/{key}')}
NativeFormatImporter:
  externalObjects: {{}}
  mainObjectFileID: 2100000
  userData:
  assetBundleName:
  assetBundleVariant:
""")


def make_item(slug, fn):
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    fn()
    bpy.ops.object.select_all(action="SELECT")
    bpy.context.view_layer.objects.active = bpy.context.selected_objects[0]
    bpy.ops.object.convert(target="MESH")
    # Join to one renderer and one draw per shared finish; bake transforms around the pickup's
    # floor-level pivot so scene code can bob it without visible offset or scaling surprises.
    bpy.ops.object.join()
    ob = bpy.context.object
    ob.name = slug
    ob.data.name = slug + " mesh"
    bpy.context.scene.cursor.location = (0,0,0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.validate()
    ob.data.calc_loop_triangles()
    path = OUT / "Models" / f"{slug}.fbx"
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, bake_anim=False, object_types={"MESH"},
                             use_mesh_modifiers=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", mesh_smooth_type="OFF", add_leaf_bones=False)
    keys = [slot.material.name.removeprefix("FPActive_") for slot in ob.material_slots if slot.material]
    model_meta(path, sorted(set(keys)))
    ico = OUT / "Icons" / f"{slug}.png"
    icon_render(ob, ico)
    meta = re.sub(r"^guid: [a-f0-9]+", f"guid: {guid(f'icon/{slug}')}", PNG_META, count=1, flags=re.M)
    write(ico.with_suffix(".png.meta"),meta)
    print(f"ACTIVE_ASSET {slug} {tuple(round(x, 3) for x in ob.dimensions)} {len(ob.data.loop_triangles)} triangles")


def main():
    for folder in ("Models","Icons","Materials"):
        (OUT/folder).mkdir(parents=True, exist_ok=True)
    for folder in (OUT,OUT/"Models",OUT/"Icons",OUT/"Materials"):
        dest = folder.with_suffix(".meta")
        if not dest.exists():
            write(dest, f"""fileFormatVersion: 2
guid: {guid(folder.name)}
folderAsset: yes
DefaultImporter:
  externalObjects: {{}}
  userData:
  assetBundleName:
  assetBundleVariant:
""")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mats()
    for key in PALETTE:
        write_material(key)
    for slug, fn in [
        ("panic-button",panic),("broken-megaphone",megaphone),
        ("cassette-rewind",cassette),("dead-silence",silence),
        ("comfort-blanket",blanket),("emergency-battery",battery),
        ("old-photograph",photograph),("faulty-speaker",speaker),
    ]:
        make_item(slug,fn)


if __name__ == "__main__":
    main()
