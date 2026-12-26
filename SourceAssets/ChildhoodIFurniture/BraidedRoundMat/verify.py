"""Re-import old and new FBX, validate fitted bounds/UV and scene contact, render same camera."""
import bpy, bmesh, math, sys
from pathlib import Path
from mathutils import Vector
args=sys.argv[sys.argv.index('--')+1:]
root=Path(args[0]);oldatlas=Path(args[1]);proof=Path(args[2]);proof.mkdir(parents=True,exist_ok=True)
old=root/'Assets/_Game/Art/Environment/Stage04/Decoration/BraidedRoundMat.fbx'
out=root/'Assets/_Game/Resources/ChildhoodIFurniture/BraidedRoundMat'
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
    if name=='FPR_BraidedRoundMat':
        normal=n.new('ShaderNodeTexImage');normal.image=bpy.data.images.load(str(out/'MatNormal.png'));normal.image.colorspace_settings.name='Non-Color'
        norm=n.new('ShaderNodeNormalMap');norm.inputs['Strength'].default_value=1;l.new(normal.outputs['Color'],norm.inputs['Color']);l.new(norm.outputs['Normal'],p.inputs['Normal'])
    return ma
def inspect(path):
    clean();bpy.ops.import_scene.fbx(filepath=str(path))
    obs=[o for o in bpy.context.scene.objects if o.type=='MESH']
    vv=[o.matrix_world@v.co for o in obs for v in o.data.vertices]
    lo=[min(v[k] for v in vv) for k in range(3)];hi=[max(v[k] for v in vv) for k in range(3)]
    print(path.name,'bounds',lo,hi,'meshes',len(obs),'materials',[[m.name for m in o.data.materials] for o in obs])
    return obs,lo,hi
def render(which,obs,ma):
    for o in obs:o.data.materials.clear();o.data.materials.append(ma)
    bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.001))
    floor=bpy.data.materials.new('floor');floor.diffuse_color=(.073,.068,.061,1);floor.use_nodes=True
    p=floor.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(.073,.068,.061,1);p.inputs['Roughness'].default_value=.84
    bpy.context.object.data.materials.append(floor)
    def aim(o,pt):o.rotation_euler=(Vector(pt)-o.location).to_track_quat('-Z','Y').to_euler()
    def area(name,loc,energy,color,size):
        bpy.ops.object.light_add(type='AREA',location=loc);o=bpy.context.object;o.name=name;o.data.energy=energy;o.data.color=color;o.data.shape='DISK';o.data.size=size;aim(o,(0,0,0))
    area('soft window',(1.0,4.0,4.0),460,(1,.84,.68),3.0)
    area('cool room fill',(-3,1.2,2.6),165,(.66,.79,1),2.6)
    area('upper rim',(1,-2,3.5),270,(1,.92,.78),2.0)
    bpy.ops.object.camera_add(location=(1.0,1.5,2.4));cam=bpy.context.object;aim(cam,(0,0,0));cam.data.type='ORTHO';cam.data.ortho_scale=1.48
    sc=bpy.context.scene;sc.camera=cam;sc.world=bpy.data.worlds.new('Room');sc.world.use_nodes=True;sc.world.node_tree.nodes.get('Background').inputs[0].default_value=(.20,.18,.16,1);sc.world.node_tree.nodes.get('Background').inputs[1].default_value=.30
    sc.render.engine='CYCLES';sc.cycles.samples=28;sc.cycles.use_denoising=False
    sc.render.resolution_x=670;sc.render.resolution_y=670;sc.render.resolution_percentage=100
    sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
    sc.render.filepath=str(proof/f'fp-braided-round-mat-{which}.png')
    bpy.ops.render.render(write_still=True)
    if which=='after':
        aim(cam,(.26,.08,.008));cam.data.ortho_scale=.34
        sc.render.filepath=str(proof/'fp-braided-round-mat-detail.png')
        bpy.ops.render.render(write_still=True)
obs,lo0,hi0=inspect(old);render('before',obs,material('Household',oldatlas))
obs,lo1,hi1=inspect(out/'Model.fbx')
assert len(obs)==1
assert all(abs(a-b)<.000003 for a,b in zip(lo0+hi0,lo1+hi1))
for o in obs:
    assert o.data.uv_layers.active
    assert all(math.isfinite(c) and 0<=c<=1 for d in o.data.uv_layers.active.data for c in d.uv)
    o.data.calc_loop_triangles();area=min(t.area for t in o.data.loop_triangles)
    assert area>1e-12
    bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=1e-7)
    assert all(e.is_manifold for e in bm.edges),sum(not e.is_manifold for e in bm.edges)
    assert all(f.calc_area()>1e-12 for f in bm.faces)
    print('triangles',len(o.data.loop_triangles),'min triangle area',area,'UV loops',len(o.data.uv_layers.active.data),'welded topology',len(bm.verts),len(bm.edges))
    bm.free()
for x,y in [(0,0),(.13,0),(-.13,0),(0,.13),(0,-.13),(.36,.20),(-.36,.20),(.36,-.20),(-.36,-.20),(.59,0),(0,.59),(-.59,0),(0,-.59)]:
    hit,p,n,index,obj,matrix=bpy.context.scene.ray_cast(bpy.context.evaluated_depsgraph_get(),Vector((x,y,-.15)),Vector((0,0,1)))
    assert hit and abs(p.z-lo0[2])<.000003
    print('base contact',x,y,p.z)
# Existing local placement supports, sampled from the actual serialized
# playroom-rabbit and toys-corner geometry. Low toys remain .025m while
# the selected train/robot/duck/sailboat slot at .035m contacts the fold.
deps=bpy.context.evaluated_depsgraph_get()
for name,x,y,base,limit in [
    ('rabbit',.01037,.23916,.025,.004),('building blocks',.41232,.01136,.025,.004),
    ('train',-.48762,-.21971,.035,.004),('robot',-.4345,-.2339,.035,.004),
    ('duck',-.34712,-.12085,.03565,.004),('sailboat',-.54595,-.17549,.035,.004)]:
    hit,p,n,index,obj,matrix=bpy.context.scene.ray_cast(deps,Vector((x,y,.15)),Vector((0,0,-1)))
    assert hit and -.0015<base-p.z<limit
    print('serialized toy support',name,'gap',base-p.z)
render('after',obs,material('FPR_BraidedRoundMat',out/'MatAlbedo.png',out/'MatSurface.png'))
