import bpy,sys,math
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]); bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(out/'Model.fbx'))
meshes=[o for o in bpy.data.objects if o.type=='MESH']; assert len(meshes)==1
o=meshes[0]; m=o.data; m.calc_loop_triangles(); vs=[o.matrix_world@v.co for v in m.vertices]
lo=[min(v[i] for v in vs) for i in range(3)]; hi=[max(v[i] for v in vs) for i in range(3)]
print('IMPORT',len(m.vertices),len(m.loop_triangles),'minArea',min(t.area for t in m.loop_triangles),'bounds',lo,hi,'pivot',tuple(o.matrix_world.translation),'materials',[x.name for x in m.materials],flush=True)
assert len(m.materials)==1 and min(t.area for t in m.loop_triangles)>1e-12
assert max(abs(a-b) for a,b in zip(lo,[-.185436636209,-.351549685001,-.01184091717]))<1e-5
assert max(abs(a-b) for a,b in zip(hi,[.185436636209,.350507646799,.489499956369]))<1e-5
assert o.matrix_world.translation.length<1e-5
uv=m.uv_layers.active; assert uv and all(0<=c<=1 for d in uv.data for c in d.uv)
def uvarea(t):
 a,b,c=[uv.data[i].uv for i in t.loops]; return abs((b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x))*.5
print('UV: min/max',min(c for d in uv.data for c in d.uv),max(c for d in uv.data for c in d.uv),'zero planar-area',sum(uvarea(t)<1e-10 for t in m.loop_triangles),flush=True)
upper=[v for v in vs if v.z>.40]; print('upper silhouette +Y/-Y',sum(v.y>0 for v in upper),sum(v.y<0 for v in upper),flush=True)
from mathutils.bvhtree import BVHTree
bvh=BVHTree.FromPolygons(vs,[tuple(t.vertices) for t in m.loop_triangles],all_triangles=True)
for x in [-.16,.16]:
 hit,normal,index,distance=bvh.ray_cast(Vector((x,0,-.08)),Vector((0,0,1))); print('ground rail',x,tuple(hit) if hit else 'missing',flush=True); assert hit is not None and abs(hit.z-lo[2])<.006
mat=m.materials[0]; mat.use_nodes=True; mat.node_tree.nodes.clear(); n=mat.node_tree.nodes; L=mat.node_tree.links
p=n.new('ShaderNodeBsdfPrincipled'); output=n.new('ShaderNodeOutputMaterial'); L.new(p.outputs['BSDF'],output.inputs['Surface'])
im=n.new('ShaderNodeTexImage'); im.image=bpy.data.images.load(str(out/'HorseAlbedo.png'));L.new(im.outputs['Color'],p.inputs['Base Color'])
su=n.new('ShaderNodeTexImage');su.image=bpy.data.images.load(str(out/'HorseSurface.png'));su.image.colorspace_settings.name='Non-Color';L.new(su.outputs['Color'],p.inputs['Metallic'])
inv=n.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;L.new(su.outputs['Alpha'],inv.inputs[1]);L.new(inv.outputs[0],p.inputs['Roughness'])

def solid(name,col,rough):
 m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*col,1);p.inputs['Roughness'].default_value=rough;return m
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.014));bpy.context.object.data.materials.append(solid('warm charcoal studio',(.072,.086,.092),.81))
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=12;scene.cycles.use_denoising=True;scene.render.threads_mode='FIXED';scene.render.threads=1
scene.render.resolution_x=600;scene.render.resolution_y=600;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Neutral studio');scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs[0].default_value=(.24,.24,.24,1);scene.world.node_tree.nodes.get('Background').inputs[1].default_value=.45
def area(name,loc,energy,col,size):
 d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=col;d.size=size;o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector((0,0,.24))-o.location).to_track_quat('-Z','Y').to_euler()
area('warm key',(2.4,3.8,4),410,(1,.85,.67),3);area('cool side',(-3,1,2.4),260,(.54,.72,1),2.6);area('top rim',(0,-2.5,4),420,(.86,.94,1),2)
data=bpy.data.cameras.new('Preview');cam=bpy.data.objects.new('Preview',data);scene.collection.objects.link(cam);scene.camera=cam
for name,loc,aim,lens in [('RockingHorse_3quarter',(1.25,1.02,.76),(0,0,.235),63),('RockingHorse_gameplay',(.95,.90,1.73),(0,0,.235),76)]:
 cam.location=loc;cam.rotation_euler=(Vector(aim)-cam.location).to_track_quat('-Z','Y').to_euler();data.lens=lens;scene.render.filepath=str(out.parent/(name+'.png'));bpy.ops.render.render(write_still=True)
print('COMPLETE')
