import bpy, json, os, sys, re, math
from mathutils import Vector
out=sys.argv[sys.argv.index('--')+1]
bpy.ops.wm.open_mainfile(filepath=os.path.join(out,'LostAndFound_ReviewV2.blend'))
scene=bpy.context.scene
scene.render.engine='CYCLES';scene.cycles.samples=6
original=[o for o in scene.objects if o.type in {'MESH','FONT'}]
deps=bpy.context.evaluated_depsgraph_get()
def make_mesh(obj,add_attribute):
 ev=obj.evaluated_get(deps)
 me=bpy.data.meshes.new_from_object(ev,preserve_all_data_layers=True,depsgraph=deps)
 if add_attribute:
  coords=[v.co.copy() for v in me.vertices]
  mn=[min(v[i] for v in coords) for i in range(3)];mx=[max(v[i] for v in coords) for i in range(3)]
  attr=me.attributes.new('FP_Generated','FLOAT_VECTOR','POINT')
  for i,v in enumerate(coords):attr.data[i].vector=[(v[j]-mn[j])/max(1e-8,mx[j]-mn[j]) for j in range(3)]
 me.transform(obj.matrix_world)
 o=bpy.data.objects.new(obj.name+' Export',me);scene.collection.objects.link(o)
 return o
def join(group,name):
 bpy.ops.object.select_all(action='DESELECT')
 for ob in group:ob.select_set(True)
 bpy.context.view_layer.objects.active=group[0];bpy.ops.object.join();o=bpy.context.object;o.name=name
 return o
def clean_uv(o,smart):
 me=o.data
 if smart:
  while len(me.uv_layers):me.uv_layers.remove(me.uv_layers[0])
  me.uv_layers.new(name='UVMap')
  bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.008);bpy.ops.object.mode_set(mode='OBJECT')
 else:
  active=me.uv_layers.active
  for layer in list(me.uv_layers):
   if layer!=active:me.uv_layers.remove(layer)
  active.name='UVMap'
 assert len(me.uv_layers)==1
def write(o,name,mattex):
 me=o.data;me.calc_loop_triangles()
 data={'name':name,'vertices':[],'normals':[],'uv':[],'parts':[]}
 mats=[m for m in me.materials]
 for i,m in enumerate(mats):
  p=next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED')
  data['parts'].append({'name':m.name,'texture':mattex(m),'metallic':p.inputs['Metallic'].default_value,'smoothness':1-p.inputs['Roughness'].default_value,'triangles':[]})
 for t in me.loop_triangles:
  # reverse winding under coordinate swap; corners encoded separately for seams and normals.
  for l in [t.loops[0],t.loops[2],t.loops[1]]:
   v=me.vertices[me.loops[l].vertex_index].co;n=me.corner_normals[l].vector;uv=me.uv_layers.active.data[l].uv
   k=len(data['vertices']);data['vertices'].append({'x':v.x,'y':v.z,'z':v.y});data['normals'].append({'x':n.x,'y':n.z,'z':n.y});data['uv'].append({'x':uv.x,'y':uv.y});data['parts'][t.material_index]['triangles'].append(k)
 # drop empty slots; meaningful triangle counts and bounds.
 data['parts']=[p for p in data['parts'] if p['triangles']]
 with open(os.path.join(out,name+'.json'),'w',encoding='utf-8') as f:json.dump(data,f,separators=(',',':'))
 print('MESH',name,len(data['vertices'])//3,[(p['name'],len(p['triangles'])//3) for p in data['parts']],flush=True)
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
 bpy.ops.export_scene.fbx(filepath=os.path.join(out,name+'.fbx'),use_selection=True,object_types={'MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',use_mesh_modifiers=True,mesh_smooth_type='FACE')
station_src=[o for o in original if not o.name.startswith('Claim slip')]
paper_src=[o for o in original if o.name.startswith('Claim slip')]
station=join([make_mesh(o,True) for o in station_src],'PigeonholeParcels')
clean_uv(station,True)
for o in original:o.hide_render=True
bpy.ops.object.select_all(action='DESELECT');station.select_set(True);bpy.context.view_layer.objects.active=station
# Bake faithfully from each original object's Generated coordinates, now preserved in attribute.
atlas=bpy.data.images.new('ParcelCabinet_Albedo',width=1024,height=1024,alpha=False)
atlas.filepath_raw=os.path.join(out,'ParcelCabinet_Albedo.png');atlas.file_format='PNG'
saved=[]
for m in station.data.materials:
 nodes=m.node_tree.nodes;links=m.node_tree.links;pr=next(n for n in nodes if n.type=='BSDF_PRINCIPLED');output=next(n for n in nodes if n.type=='OUTPUT_MATERIAL')
 prior=next((x for x in links if x.to_node==output and x.to_socket==output.inputs['Surface']),None)
 for n in list(nodes):
  if n.type=='TEX_COORD':
   for link in list(n.outputs['Generated'].links):
    dest=link.to_socket;links.remove(link);attr=nodes.new('ShaderNodeAttribute');attr.attribute_name='FP_Generated';links.new(attr.outputs['Vector'],dest)
 emit=nodes.new('ShaderNodeEmission')
 src=pr.inputs['Base Color'].links[0].from_socket if pr.inputs['Base Color'].links else None
 if src:links.new(src,emit.inputs['Color'])
 else:emit.inputs['Color'].default_value=pr.inputs['Base Color'].default_value
 links.new(emit.outputs[0],output.inputs['Surface'])
 tex=nodes.new('ShaderNodeTexImage');tex.image=atlas;nodes.active=tex
 saved.append((m,pr,output,emit,tex))
scene.render.bake.margin=5;scene.render.bake.use_clear=True
bpy.ops.object.bake(type='EMIT');atlas.save()
for m,pr,output,emit,tex in saved:
 tree=m.node_tree;tree.links.new(pr.outputs[0],output.inputs['Surface']);tree.links.new(tex.outputs['Color'],pr.inputs['Base Color']);tree.nodes.remove(emit)
write(station,'PigeonholeParcels',lambda m:'ParcelCabinet_Albedo')
# Separate paper with exact approved images and UVs.
paper=join([make_mesh(o,False) for o in paper_src],'ClaimStubs')
clean_uv(paper,False)
write(paper,'ClaimStubs',lambda m:'claim-v2-'+str(int(m.name.split('_')[-1])))
print('EXPORT_COMPLETE',flush=True)
