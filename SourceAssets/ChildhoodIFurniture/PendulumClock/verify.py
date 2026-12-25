"""Re-import old and new FBX, validate fitted bounds/UV and scene contact, render same camera."""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
args=sys.argv[sys.argv.index('--')+1:]
root=Path(args[0]);oldatlas=Path(args[1]);proof=Path(args[2]);proof.mkdir(parents=True,exist_ok=True)
old=root/'Assets/_Game/Art/Environment/Stage04/Decoration/PendulumClock.fbx'
out=root/'Assets/_Game/Resources/ChildhoodIFurniture/PendulumClock'
def clean():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def material(name,albedo,packed=None):
    ma=bpy.data.materials.new(name);ma.use_nodes=True;n=ma.node_tree.nodes;l=ma.node_tree.links
    p=n.get('Principled BSDF');p.inputs['Roughness'].default_value=.65
    tex=n.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(albedo));l.new(tex.outputs['Color'],p.inputs['Base Color'])
    if packed:
        tex=n.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(packed));tex.image.colorspace_settings.name='Non-Color'
        split=n.new('ShaderNodeSeparateColor');l.new(tex.outputs['Color'],split.inputs[0]);l.new(split.outputs[0],p.inputs['Metallic'])
        inv=n.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;l.new(tex.outputs['Alpha'],inv.inputs[1]);l.new(inv.outputs[0],p.inputs['Roughness'])
    return ma
def inspect(path):
    clean();bpy.ops.import_scene.fbx(filepath=str(path))
    obs=[o for o in bpy.context.scene.objects if o.type=='MESH']
    vv=[o.matrix_world@v.co for o in obs for v in o.data.vertices]
    lo=[min(v[k] for v in vv) for k in range(3)];hi=[max(v[k] for v in vv) for k in range(3)]
    print(path.name,'bounds',lo,hi,'meshes',len(obs),'materials',[[m.name for m in o.data.materials] for o in obs])
    return obs,lo,hi
def render(which,obs,ma):
    for o in obs:
        for i,m in enumerate(list(o.data.materials)):
            if m and m.name=='FPR_PendulumClock_Glass':
                g=bpy.data.materials.new('clear clock window proof');g.use_nodes=True
                node=g.node_tree.nodes.get('Principled BSDF');node.inputs['Base Color'].default_value=(.24,.39,.33,1);node.inputs['Roughness'].default_value=.25;node.inputs['Alpha'].default_value=.06
                o.data.materials[i]=g
            else:o.data.materials[i]=ma
    bpy.ops.mesh.primitive_plane_add(size=200,location=(0,-.001,0),rotation=(math.pi/2,0,0))
    floor=bpy.data.materials.new('floor');floor.diffuse_color=(.073,.068,.061,1);floor.use_nodes=True
    p=floor.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(.073,.068,.061,1);p.inputs['Roughness'].default_value=.84
    bpy.context.object.data.materials.append(floor)
    def aim(o,pt):o.rotation_euler=(Vector(pt)-o.location).to_track_quat('-Z','Y').to_euler()
    def area(name,loc,energy,color,size):
        bpy.ops.object.light_add(type='AREA',location=loc);o=bpy.context.object;o.name=name;o.data.energy=energy;o.data.color=color;o.data.shape='DISK';o.data.size=size;aim(o,(0,.08,.28))
    area('soft window',(1.0,4.0,4.0),460,(1,.84,.68),3.0)
    area('cool room fill',(-3,1.2,2.6),165,(.66,.79,1),2.6)
    area('upper rim',(1,-2,3.5),270,(1,.92,.78),2.0)
    bpy.ops.object.camera_add(location=(1.15,2.1,1.35));cam=bpy.context.object;aim(cam,(0,.08,.28));cam.data.type='ORTHO';cam.data.ortho_scale=.77
    sc=bpy.context.scene;sc.camera=cam;sc.world=bpy.data.worlds.new('Room');sc.world.use_nodes=True;sc.world.node_tree.nodes.get('Background').inputs[0].default_value=(.20,.18,.16,1);sc.world.node_tree.nodes.get('Background').inputs[1].default_value=.30
    sc.render.engine='CYCLES';sc.cycles.samples=32;sc.cycles.use_denoising=False
    sc.render.resolution_x=670;sc.render.resolution_y=670;sc.render.resolution_percentage=100
    sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
    sc.render.filepath=str(proof/f'fp-clock-{which}.png')
    bpy.ops.render.render(write_still=True)
obs,lo0,hi0=inspect(old)
for x,z in [(0,.12),(0,.3),(0,.45),(-.06,.22),(.06,.22)]:
    hit,p,n,index,obj,matrix=bpy.context.scene.ray_cast(bpy.context.evaluated_depsgraph_get(),Vector((x,-.03,z)),Vector((0,1,0)))
    assert hit and abs(p.y-.0005)<.00003,(x,z,p.y)
    print('legacy wall contact',x,z,p.y)
render('before',obs,material('Household',oldatlas))
obs,lo1,hi1=inspect(out/'Model.fbx')
assert len(obs)==1
assert all(abs(a-b)<.00003 for a,b in zip(lo0+hi0,lo1+hi1))
for o in obs:
    assert o.data.uv_layers.active
    assert all(0<=c<=1 for d in o.data.uv_layers.active.data for c in d.uv)
    o.data.calc_loop_triangles();area=min(t.area for t in o.data.loop_triangles)
    assert area>1e-12
    print('triangles',len(o.data.loop_triangles),'min triangle area',area,'UV loops',len(o.data.uv_layers.active.data))

# Check attachment back stays exactly at the original wall gap .0005m.
for x,z in [(0,.12),(0,.3),(0,.45),(-.06,.22),(.06,.22)]:
    hit,p,n,index,obj,matrix=bpy.context.scene.ray_cast(bpy.context.evaluated_depsgraph_get(),Vector((x,-.03,z)),Vector((0,1,0)))
    assert hit and abs(p.y-.0005)<.00003,(x,z,p.y)
    print('wall contact',x,z,p.y)
render('after',obs,material('FPR_PendulumClock',out/'ClockAlbedo.png',out/'ClockSurface.png'))
