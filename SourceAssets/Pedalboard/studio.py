"""Model review lights and URP material previews. Unity remains authoritative."""
import re
import bpy
from mathutils import Vector as V


def material(mat, directory):
    src = (directory / (mat.name+'.mat')).read_text(encoding="utf-8-sig")
    textures = {}
    for meta in directory.glob('*.png.meta'):
        guid = re.search(r'guid: (\w+)', meta.read_text())[1]
        textures[guid] = meta.with_suffix('')

    def color(key):
        label = re.search(rf'- _{key}: (.*)', src)[1]
        return tuple(float(x) for x in re.findall(r'[rgba]: ([\d.e-]+)', label))

    def scalar(key):
        return float(re.search(rf'- _{key}: ([\d.e-]+)',src)[1])

    def texture(key, loc):
        m = re.search(rf'- _{key}:\s+m_Texture: .*?guid: (\w+)', src)
        if not m:
            return
        img = bpy.data.images.load(str(textures[m[1]]), check_existing=True)
        if key != 'BaseMap':
            img.colorspace_settings.name = 'Non-Color'
            img.alpha_mode = 'CHANNEL_PACKED'
        img.pack()
        node = tree.nodes.new('ShaderNodeTexImage')
        node.image = img
        node.location = loc
        return node

    mat.use_nodes = True
    tree = mat.node_tree
    surface = tree.nodes.get('Principled BSDF')
    ink = texture('BaseMap',(-730,270))
    tint = color('BaseColor')
    mat.diffuse_color = tint
    surface.inputs['Base Color'].default_value = tint
    surface.inputs['Alpha'].default_value = tint[3]
    if ink:
        tree.links.new(ink.outputs['Color'],surface.inputs['Base Color'])
    metal = texture('MetallicGlossMap',(-740,-40))
    surface.inputs['Metallic'].default_value = scalar('Metallic')
    surface.inputs['Roughness'].default_value = 1 - scalar('Smoothness')
    if metal:
        tree.links.new(metal.outputs['Color'], surface.inputs['Metallic'])
        gloss = tree.nodes.new('ShaderNodeMath')
        gloss.operation = 'SUBTRACT'
        gloss.inputs[0].default_value = 1.0
        gloss.location = (-370, -120)
        tree.links.new(metal.outputs['Alpha'], gloss.inputs[1])
        tree.links.new(gloss.outputs[0], surface.inputs['Roughness'])
    emission = color('EmissionColor')
    if max(emission[:3]):
        surface.inputs['Emission Color'].default_value = emission
        surface.inputs['Emission Strength'].default_value = 1.0


def area(name, xyz, aim, color, size, power):
    lamp = bpy.data.lights.new(name, 'AREA')
    lamp.shape = 'DISK'
    lamp.size = size
    lamp.energy = power
    lamp.color = color
    ob = bpy.data.objects.new(name, lamp)
    bpy.context.collection.objects.link(ob)
    ob.location = xyz
    ob.rotation_euler = (V(aim)-V(xyz)).to_track_quat('-Z','Y').to_euler()
    return ob


def stage(scene):
    area("Desk lamp",(-1.3,-1.7,2.1),(0,0,0),(1,.73,.47),1.85,81)
    area("Courtyard", (1.3,.5,1.9),(0,0,.1),(.38,.60,1.),2.1,68)
    area("Card", (.7,-2.3,.6),(0,0,0),(.93,.88,.79),2.6,42)
    data=bpy.data.cameras.new("Rehearsal")
    data.type='ORTHO'
    data.ortho_scale=3.48
    cam=bpy.data.objects.new(data.name,data)
    bpy.context.collection.objects.link(cam)
    cam.location=(.03,-4.5,4.6)
    cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler()
    scene.camera=cam
    scene.world=bpy.data.worlds.new("Bedroom")
    scene.world.color=(.052,.065,.09)
    scene.render.engine='CYCLES'
    scene.cycles.samples=6
    scene.cycles.use_denoising=True
    scene.render.resolution_x=1360
    scene.render.resolution_y=1180
    scene.render.resolution_percentage=100
    scene.view_settings.view_transform='AgX'
    scene.view_settings.look='AgX - Medium High Contrast'
