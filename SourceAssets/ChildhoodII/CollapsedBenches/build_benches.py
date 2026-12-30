import os,sys,math,bpy,bmesh
from math import sin,cos,pi
from mathutils import Vector
from pathlib import Path
out=Path(__file__).parent
repo=next(p for p in Path(__file__).resolve().parents if (p/'Assets/_Game/Resources/ChildhoodIFurniture/KenneyLowBench').is_dir())
out=Path(sys.argv[sys.argv.index('--')+1]).resolve() if '--' in sys.argv else repo/'Builds/FP_CH2_CollapsedBench_ReviewB'
out.mkdir(parents=True,exist_ok=True)
shared=repo/'Assets/_Game/Resources/ChildhoodIFurniture/KenneyLowBench'
original=(repo/'SourceAssets/ChildhoodIFurniture/KenneyLowBench/make.py').read_text(encoding='utf-8-sig')
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.context.preferences.filepaths.save_version=0
mat=bpy.data.materials.new('FPR_CH2_DampOakBench');mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF');L=mat.node_tree.links
im=mat.node_tree.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(shared/'BenchAlbedo.png'))
mix=mat.node_tree.nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1;mix.inputs[2].default_value=(.58,.51,.43,1);L.new(im.outputs['Color'],mix.inputs[1]);L.new(mix.outputs[0],p.inputs['Base Color'])
su=mat.node_tree.nodes.new('ShaderNodeTexImage');su.image=bpy.data.images.load(str(shared/'BenchSurface.png'));su.image.colorspace_settings.name='Non-Color';L.new(su.outputs['Color'],p.inputs['Metallic'])
inv=mat.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;L.new(su.outputs['Alpha'],inv.inputs[1]);L.new(inv.outputs[0],p.inputs['Roughness'])
# Reuse original approved joinery, real bevels, three different oak grain textures.
body=original[original.index('parts=[]'):original.index('bpy.ops.object.select_all(action=\'DESELECT\')\nfor o,k,g in parts:o.select_set(True)')]
def clamp(x):return max(0,min(1,x))
def smooth(x):x=clamp(x);return x*x*(3-2*x)
def make(variant):
    recipe=body
    if variant=='B':
        # The central seat board fractured at a joint. Retain the original total length
        # and visible oak endgrain; gap is 20 mm, not an extra decoration or obstacle.
        recipe=recipe.replace(" box('wide worn oak seat board %d'%j,(0,yy,.443),(.987,.170,.054),j,0,.0095,5)",
          " if j==1:\n  box('long fractured middle plank',(-.156,yy,.443),(.675,.170,.054),j,0,.008,4)\n  box('short slipped middle plank',(.347,yy,.440),(.293,.170,.054),j,0,.008,4)\n else:\n  box('wide worn oak seat board %d'%j,(0,yy,.443),(.987,.170,.054),j,0,.0095,5)")
    g=globals().copy();g['variant']=variant;exec(recipe,g);parts=g['parts']
    # Asymmetric structural field: one leg buckles into the stretcher, seat sags at the
    # connected corner while the other feet remain on the floor. All joinery gets the
    # same field, keeping pegs, planks, rails and support attached.
    sx=1 if variant=='A' else -1
    sy=-1 if variant=='A' else 1
    severity=.105 if variant=='A' else .155
    for o,k,grain in parts:
        for v in o.data.vertices:
            x,y,z=v.co
            u=smooth((sx*x+.095)/.52);w=smooth((sy*y+.085)/.31);h=clamp(z/.47)
            stress=u*w
            # One support knee bows inward; at its top the lowered seat and mortise meet.
            xx=x-sx*.086*sin(pi*h)*stress
            yy=y-sy*.035*sin(pi*h)*stress
            zz=z-severity*h**1.25*stress
            if variant=='B' and 'short slipped' in o.name:
                # A plank edge has settled 26 mm onto the remaining apron.
                q=smooth((x-.19)/.30);zz-=.026*q;yy+=.009*q
            if variant=='B' and 'wide worn oak seat board 2' in o.name:
                zz-=.012*(sin(x/.987*pi+.4)**2)*smooth((z-.4)/.07)
            v.co=(xx,yy,zz)
        o.data.update()
    bpy.ops.object.select_all(action='DESELECT')
    for o,k,g in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[-1][0];bpy.ops.object.join();o=bpy.context.object;o.name='CH2_CollapsedBench_'+variant
    bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(o.data);bm.free()
    # Target is EXACT old authored cube extents .1.04×.52×.67, with bottom at 0.
    vs=[v.co.copy() for v in o.data.vertices];lo=[min(x[i] for x in vs) for i in range(3)];hi=[max(x[i] for x in vs) for i in range(3)]
    for v in o.data.vertices:
        x,y,z=v.co;zfit=(z-lo[2])*.52/(hi[2]-lo[2])
        # Existing visual cubes sit 3 cm above the inherited floor collider top.
        # Only the very bottom of the feet reaches that floor; seat top / XZ extents hold.
        zfit-=.03*(1-smooth(zfit/.105))
        v.co=((x-(lo[0]+hi[0])/2)*1.04/(hi[0]-lo[0]),(y-(lo[1]+hi[1])/2)*.67/(hi[1]-lo[1]),zfit)
    o.data.update();o.data.calc_loop_triangles();bpy.context.view_layer.update()
    return o,{'variant':variant,'triangles':len(o.data.loop_triangles),'dimensions':[float(x) for x in o.dimensions]}
A,sa=make('A');B,sb=make('B')
# Store the isolated editable variants (source preview) with the original maps packed.
for i in [im.image,su.image]:i.pack()
A.location=(-.70,0,0);B.location=(.70,0,0)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'CollapsedBenches_Review.blend'))
# Four old authored positions relative to group; all keep 1.04 / .52 / .67 size and individual yaw.
sample=[]
for j,(pos,yaw,model) in enumerate([(1.425,4,A),(.475,12,B),(-.475,20,A),(-1.425,28,B)]):
    o=bpy.data.objects.new('Actual authored bench '+str(j+1),model.data);bpy.context.collection.objects.link(o);o.location=(0,pos,.03);o.rotation_euler[2]=math.radians(yaw);sample.append(o)
for o in [A,B]:o.hide_render=True
import json
(out/'bench-stats.json').write_text(json.dumps({'models':[sa,sb],'legacyUnityScale':[1.04,.52,.67],'legacyUnityCenterY':.29,'legacyYaws':[4,12,20,28]},indent=2),encoding='utf8')
# Real Blender review; no fake game camera screenshot.
def plain(n,col,rough=.8):
    m=bpy.data.materials.new(n);m.use_nodes=True;m.diffuse_color=(*col,1);p=m.node_tree.nodes['Principled BSDF'];p.inputs['Base Color'].default_value=(*col,1);p.inputs['Roughness'].default_value=rough;return m
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.002));o=bpy.context.object;o.data.materials.append(plain('Review only charcoal floor',(.081,.087,.085),.84))
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=12;scene.cycles.use_denoising=True
scene.render.threads_mode='FIXED';scene.render.threads=2;scene.render.resolution_x=1024;scene.render.resolution_y=780;scene.render.resolution_percentage=100
world=bpy.data.worlds.new('Dim neutral world');scene.world=world;world.use_nodes=True;world.node_tree.nodes['Background'].inputs['Color'].default_value=(.23,.25,.27,1);world.node_tree.nodes['Background'].inputs['Strength'].default_value=.36
def lamp(pos,e,c,size):
    bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.data.energy=e;o.data.color=c;o.data.size=size;o.rotation_euler=(Vector((0,0,.25))-o.location).to_track_quat('-Z','Y').to_euler()
lamp((2.3,-1.5,3.8),440,(.95,.80,.62),3.3);lamp((-2.0,1.8,3.5),270,(.65,.80,1),2.6);lamp((1.5,2.1,2.8),250,(.85,.88,1),2.1)
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO'
# Show model profiles in 3/4 closeup side-by-side, not four tiny bench variants.
for o in sample:o.hide_render=True
for o in [A,B]:o.hide_render=False;o.location.z=.03
cam.location=(3.0,-5.7,2.4);cam.rotation_euler=(Vector((0,0,.25))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=2.8
scene.render.filepath=str(out/'BenchVariants_34.png');bpy.ops.render.render(write_still=True)
for o in [A,B]:o.hide_render=True
for o in sample:o.hide_render=False
# Exact original relative layout: side row in empty-stage. 52-degree elevated inspection.
cam.location=(3.1,-3.55,.25+math.hypot(3.1,3.55)*math.tan(math.radians(52)));cam.rotation_euler=(Vector((0,0,.25))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=4.4
scene.render.filepath=str(out/'BenchRow_52.png');bpy.ops.render.render(write_still=True)
print('COMPLETE',sa,sb)
