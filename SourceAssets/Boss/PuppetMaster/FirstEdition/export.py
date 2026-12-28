"""Export the neutral mechanical joints, then pose the model for its cover only."""
import bpy,math,sys
from mathutils import Vector
from pathlib import Path
src=Path(__file__).parent
scene=next(s for s in bpy.data.scenes if s.name.startswith('Clockmaker |'))
bpy.context.window.scene=scene
dst=src.parents[2]/'Assets/_Game/Art/Bosses/PuppetMaster/Resources/Clockmaker'
dst.mkdir(parents=True,exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(dst/'Clockmaker.fbx'),object_types={'MESH'},
    bake_anim=False,axis_forward='-Z',axis_up='Y',use_mesh_modifiers=True,
    apply_scale_options='FBX_SCALE_UNITS',path_mode='STRIP',add_leaf_bones=False)
def joint(name):return next(o for o in scene.objects if o.name.split('.')[0]=='FP_CM_'+name)
def pose(name,x,y,z): joint(name).rotation_euler=tuple(math.radians(v) for v in (x,y,z))
pose('Chest',2,-5,9); pose('Mask',-8,12,-2); pose('Jaw',-12,0,0)
pose('ArmR',-38,-21,6);pose('ElbowR',-32,15,-9);pose('PalmR',29,-11,8)
pose('ArmL',-9,24,-4);pose('ElbowL',-22,7,9)
pose('Yoke',4,7,-9)
pose('HipR',-3,-6,9);pose('HipL',10,7,0)
scene.view_layers[0].update()
# Preview strings use the same attachment points as the runtime cords.
for name,x in [('PalmR',1.09),('PalmL',-1.09),('ElbowR',.652),('ElbowL',-.652),('KneeL',-.39),('KneeR',.39),('Mask',0),('Chest',.07)]:
    curve=bpy.data.curves.new('Flax','CURVE');curve.dimensions='3D';curve.bevel_depth=.007
    spline=curve.splines.new('POLY');spline.points.add(10)
    bottom=joint(name).matrix_world.translation.copy()
    if name=='Mask':bottom=joint(name).matrix_world@Vector((-.052,.046,.334))
    if name=='Chest':bottom=joint(name).matrix_world@Vector((.08,.26,.43))
    top=joint('Yoke').matrix_world@Vector((x,0,-.045))
    for j in range(11):
        u=j/10
        p=bottom.lerp(top,u)+Vector((.037,.013,-.064))*math.sin(math.pi*u)
        spline.points[j].co=(*p,1)
    scene.collection.objects.link(bpy.data.objects.new('Thread',curve))
# Dramatic curtain and worn boards belong to the portrait stage only.
def stage_material(label,base):
    material=bpy.data.materials.new(label)
    material.use_nodes=True
    p=next(x for x in material.node_tree.nodes if x.type=='BSDF_PRINCIPLED')
    p.inputs['Base Color'].default_value=(*base,1)
    p.inputs['Roughness'].default_value=.79
    return material
fabric=stage_material('Moth eaten velvet',(.009,.028,.028))
timber=stage_material('Stage boards',(.075,.043,.027))
for label,isfloor in [('Warped boards',True),('Scalloped curtain',False)]:
    verts=[];faces=[]
    for i in range(600):
        a=i*.015-4.5
        b=i+1
        h=2.1+.138*math.cos(12*a)+.043*math.sin(25*a)+.04*math.sin(8*a)
        if isfloor:
            h=-.068-(.016 if i%23==0 else .0)+.004*math.cos(1.7*a)
            verts.extend([(a,-6,h),(a,4,h)])
        else:verts.extend([(a,h,-.14),(a,h+.11,6.7)])
        if i:faces.append((i*2-2,i*2,i*2+1,i*2-1))
    mesh=bpy.data.meshes.new(label)
    mesh.from_pydata(verts,[],faces)
    mesh.materials.append(timber if isfloor else fabric)
    if not isfloor:mesh.polygons.foreach_set('use_smooth',[True]*len(faces))
    scene.collection.objects.link(bpy.data.objects.new(label,mesh))
for o in scene.objects:
    if o.type=='LIGHT':
        if o.location.x<-1:
            o.data.energy=265
            o.data.size=1.55
        elif o.location.y>1:
            o.data.energy=214
            o.data.size=1.65
        elif o.location.x>2:o.data.energy=28
scene.world.color=(.008,.013,.017)
scene.view_settings.look='AgX - Medium High Contrast'
scene.cycles.samples=22
scene.render.filepath=str(src/'Portrait.png')
# The hero pose is a separate editable scene, never the bind pose used for re-export.
if bpy.app.background:
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            area.spaces.active.region_3d.view_perspective='CAMERA'
            area.spaces.active.overlay.show_overlays=False
            area.spaces.active.shading.color_type='TEXTURE'
    bpy.ops.wm.save_as_mainfile(filepath=str(src/'Theatre.blend'),compress=True)
if '--skip-render' not in sys.argv:bpy.ops.render.render(write_still=True)
