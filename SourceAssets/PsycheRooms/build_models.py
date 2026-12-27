"""Blender 5.2. Build all objects with blender -b --factory-startup --python-exit-code 1 --python SourceAssets/PsycheRooms/build_models.py
Individual FBX names can follow --. Interactive Blender MCP can use build() in an empty scene.
"""
from pathlib import Path
import sys
import bpy
import importlib
from mathutils import Matrix

HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[1]
OUT = PROJECT / 'Assets/_Game/Resources/PsycheRooms'
sys.path.insert(0,str(HERE))
try:
    import atelier as a
    import fort
    import spool
    import bellows
    import studio
    import memories
    importlib.reload(a)
    importlib.reload(fort)
    importlib.reload(spool)
    importlib.reload(bellows)
    importlib.reload(studio)
    importlib.reload(memories)
finally:
    sys.path.remove(str(HERE))

SCENE = 'Family Portrait • Утешение и Срыв'
models = [
    ('QuiltRest',fort.quilt_rest,(-3,0,0)),
    ('QuiltCanopy',fort.canopy,(-3,0,0)),
    ('Rabbit',fort.rabbit,(-4.64,-.85,0)),
    ('ToyTrain',fort.train,(-2.2,-1.62,0)),
    ('QuiltPortal',fort.portal,(-3,2.52,0)),
    ('QuiltLeaf',fort.quilt_door,(-3,2.52,1.255)),
    ('QuiltSill',fort.quilt_sill,(-3,1.64,0)),
    ('TapeDeck',spool.deck,(3,0,0)),
    ('TapeWheel',spool.wheel,(3,.061,.543)),
    ('Snarl',spool.snarl,(3,0,0)),
    ('Unwound',spool.unwound,(4.61,-.77,0)),
    ('Cassette',spool.cassette,(2.21,-1.62,0)),
    ('TapePortal',spool.portal,(3,2.52,0)),
    ('TapeLeaf',spool.leaf,(3,2.52,1.255)),
    ('TapeSill',spool.sill,(3,1.64,0)),
    ('DeepBreath',bellows.build,(0,-1.24,0)),
    ('Braid',memories.braid,(-3,0,.001)),
    ('Exposure',memories.exposure,(3,0,0)),
    ('Garland',memories.garland,(-5,2.4,2.26)),
    ('Darkroom',memories.darkroom,(5,2.4,2.26)),
]


def make_material():
    mat = bpy.data.materials.get('FP_Psyche')
    if mat:
        return mat
    mat = bpy.data.materials.new('FP_Psyche')
    if mat.node_tree is None:
        mat.use_nodes = True
    nodes = mat.node_tree.nodes
    surface = next(n for n in nodes if n.type == 'BSDF_PRINCIPLED')
    ink = nodes.new('ShaderNodeVertexColor')
    ink.layer_name = 'Patina'
    ink.location = (-780,230)
    def math_node(op, value, location):
        node = nodes.new('ShaderNodeMath')
        node.operation = op
        node.inputs[1].default_value = value
        node.location = location
        mat.node_tree.links.new(ink.outputs['Alpha'], node.inputs[0])
        return node.outputs[0]
    srgb = nodes.new('ShaderNodeGamma')
    srgb.inputs[1].default_value = 2.2
    srgb.location = (-440,330)
    mat.node_tree.links.new(ink.outputs['Color'], srgb.inputs[0])
    mat.node_tree.links.new(srgb.outputs[0], surface.inputs['Base Color'])
    mat.node_tree.links.new(srgb.outputs[0], surface.inputs['Emission Color'])
    glow = nodes.new('ShaderNodeMath')
    glow.operation = 'MULTIPLY'
    glow.inputs[1].default_value = 3.2
    glow.location = (-220, -350)
    mat.node_tree.links.new(math_node('GREATER_THAN', .86, (-490,-340)), glow.inputs[0])
    mat.node_tree.links.new(glow.outputs[0], surface.inputs['Emission Strength'])
    mat.node_tree.links.new(math_node('GREATER_THAN', .58, (-490,75)),surface.inputs['Metallic'])
    rough = nodes.new('ShaderNodeMath')
    rough.operation = 'SUBTRACT'
    rough.inputs[0].default_value = .88
    rough.location = (-245,-125)
    mat.node_tree.links.new(math_node('MULTIPLY',.76,(-490,-126)),rough.inputs[1])
    mat.node_tree.links.new(rough.outputs[0], surface.inputs['Roughness'])
    return mat


def export_model(name, obj):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+'.fbx')), use_selection=True,
        object_types={'MESH'}, axis_forward='-Z', axis_up='Y',apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, mesh_smooth_type='FACE',
        add_leaf_bones=False, bake_anim=False, path_mode='STRIP',colors_type='LINEAR')


def export_edits(names):
    """Export the saved edit-mode geometry without baking the diorama layout into it."""
    if not names or not set(names) <= {name for name, _, _ in models}:
        raise ValueError('Specify one or more known model names after export-edits')
    bpy.ops.wm.open_mainfile(filepath=str(HERE/'PsycheRooms.blend'), load_ui=False)
    scene = bpy.context.scene
    if scene.name != SCENE:
        raise RuntimeError('Expected the Family Portrait authoring scene')
    parts = {}
    for obj in scene.objects:
        key = obj.get('fp_asset')
        if key not in names or obj.get('linked_preview'):
            continue
        if key in parts or obj.type != 'MESH' or not obj.data.color_attributes:
            raise ValueError(f'Expected one source mesh with vertex colours for {key}')
        parts[key] = obj
    if set(parts) != set(names):
        raise ValueError(f'Missing source objects: {set(names) - set(parts)}')
    # In this disposable background session, ignore viewport visibility and object placement.
    for layer in bpy.context.view_layer.layer_collection.children:
        layer.exclude = layer.hide_viewport = layer.collection.hide_viewport = False
    OUT.mkdir(exist_ok=True, parents=True)
    for name, obj in parts.items():
        obj.hide_viewport = obj.hide_select = False
        obj.hide_set(False)
        obj.matrix_world = Matrix.Identity(4)
        bpy.context.view_layer.update()
        export_model(name, obj)


def build(only=()):
    scene = bpy.context.scene
    if scene.name != SCENE:
        raise RuntimeError('Choose the separate Family Portrait review scene')
    OUT.mkdir(exist_ok=True, parents=True)
    mat = make_material()
    objects = {}
    for name, fn, place in models:
        if only and name not in only:
            continue
        a.rng.seed(name)
        fn()
        obj = a.bake(name)
        obj.data.materials.append(mat)
        export_model(name, obj)
        x,y,z = place
        obj.location = (-x,-y,z)
        obj['fp_asset'] = name
        objects[name] = obj
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = None
    return objects


def setup_review(scene):
    for screen in bpy.data.screens:
        if not screen.name.startswith('Layout'):
            continue
        for area in screen.areas:
            if area.type != 'VIEW_3D':
                continue
            sp = area.spaces.active
            sp.overlay.show_extras = sp.overlay.show_floor = sp.overlay.show_cursor = False
            sp.overlay.show_axis_x = sp.overlay.show_axis_y = False
            sp.shading.type = 'SOLID'
            sp.shading.color_type = 'VERTEX'
            sp.shading.show_cavity = True
            sp.shading.cavity_type = 'BOTH'
            sp.region_3d.view_rotation = scene.camera.rotation_euler.to_quaternion()
            sp.region_3d.view_location = (0,0,1.04)
            sp.region_3d.view_distance = 9.6
            sp.region_3d.view_perspective = 'ORTHO'


def store_scene(scene, library_path=None):
    assert scene.name == SCENE
    if bpy.app.background:
        setup_review(scene)
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.wm.save_as_mainfile(filepath=str(HERE/'PsycheRooms.blend'),compress=True)
    else:
        # Export only the authored scene, without modifying an open user file.
        assert library_path
        bpy.data.libraries.write(library_path, {scene}, fake_user=True, compress=True)


if __name__ == '__main__':
    # Command-line authoring always takes place in its own empty Blender process.
    if not bpy.app.background:
        raise RuntimeError('Call build in a new scene from MCP')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    only = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    if only and only[0] == 'export-edits':
        export_edits(only[1:])
    elif len(only) == 2 and only[0] == 'open-library':
        # Turn the MCP scene export into a normal, directly openable Blender file.
        empty = bpy.context.scene
        with bpy.data.libraries.load(only[1], link=False) as (source, target):
            assert SCENE in source.scenes
            target.scenes = [SCENE]
        bpy.context.window.scene = bpy.data.scenes[SCENE]
        bpy.data.scenes.remove(empty)
        store_scene(bpy.context.scene)
    else:
        bpy.context.scene.name = SCENE
        parts = build(only)
        if not only:
            studio.stage(parts, make_material())
            store_scene(bpy.context.scene)
