import bpy,sys,json,math,hashlib,uuid,os,re
from pathlib import Path
from mathutils import Vector
from mathutils.kdtree import KDTree
v=Path(sys.argv[sys.argv.index('--')+1]);repo=v.parent.parent;stage=v/'Integration';bpy.ops.wm.open_mainfile(filepath=str(v/'Source'/'Sonya_MakeHuman_V5b.blend'))
rig=bpy.data.objects['Sonya_Rig'];body=bpy.data.objects['Anatomical head, neck and hands'];sc=bpy.context.scene
rig.animation_data_clear();rig.location=(0,0,0)
for b in rig.pose.bones:b.matrix_basis.identity()
sc.frame_set(1);bpy.context.view_layer.update();bones={b.name:{'head':list(b.head_local),'tail':list(b.tail_local),'matrix':[list(r) for r in b.matrix_local],'parent':b.parent.name if b.parent else None} for b in rig.data.bones}
# Bake only the three actual body masks, never export deleted helper/under-clothing geometry.
# Retain original vertex IDs through the modifier stack, then reconstruct exact
# original shape keys on the resulting UV/material/skin mesh.
old=body.data;keys=old.shape_keys.key_blocks;shape={k.name:[p.co.copy() for p in k.data] for k in keys if k.name in ('Basis','MouthOpen','Blink')};assert len(shape)==3
weights=[[(body.vertex_groups[g.group].name,g.weight) for g in p.groups if body.vertex_groups[g.group].name in bones] for p in old.vertices]
a=old.attributes.new('SonyaOrigVertex','INT','POINT');a.data.foreach_set('value',list(range(len(old.vertices))))
for m in body.modifiers:
 if m.type!='MASK':m.show_viewport=False
bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get();ev=body.evaluated_get(dg);mesh=bpy.data.meshes.new_from_object(ev,preserve_all_data_layers=True,depsgraph=dg);idx=[p.value for p in mesh.attributes['SonyaOrigVertex'].data];assert len(idx)==8550 and len(set(idx))==len(idx);assert all((mesh.vertices[i].co-shape['Basis'][j]).length<1e-5 for i,j in enumerate(idx));mesh.attributes.remove(mesh.attributes['SonyaOrigVertex'])
for m in list(body.modifiers):body.modifiers.remove(m)
body.data=mesh;body.vertex_groups.clear()
for name in bones:
 group=body.vertex_groups.new(name=name)
 for i,j in enumerate(idx):
  for n,w in weights[j]:
   if n==name and w>0:group.add([i],w,'REPLACE')
for name,coords in shape.items():
 k=body.shape_key_add(name=name,from_mix=False)
 for i,j in enumerate(idx):k.data[i].co=coords[j]
 k.value=0
m=body.modifiers.new('Armature','ARMATURE');m.object=rig
# Keep lashes attached through blink. Transfer existing eyelid morph to the
# tiny transparent lash mesh, only from nearby affected eyelid vertex samples.
orig=shape['Basis'];blink=shape['Blink'];tree=KDTree(len(orig));
for i,p in enumerate(orig):tree.insert(p,i)
tree.balance();lashes=bpy.data.objects['Eyelashes'];lashes.shape_key_add(name='Basis',from_mix=False);blink_l=lashes.shape_key_add(name='Blink',from_mix=False)
for vert in lashes.data.vertices:
 p=vert.co;near=tree.find_n(p,6);f=[1/(d+.0015)**2 for _,i,d in near];delta=sum(((blink[i]-orig[i])*w for (_,i,d),w in zip(near,f)),Vector())/sum(f);blink_l.data[vert.index].co=p+delta
# Existing render uses level 1 subdivision on surfaces. Bake the smooth
# assets except the already dense hoodie and entirely interior teeth/tongue.
for o in [x for x in sc.objects if x.type=='MESH']:
 for m in list(o.modifiers):
  if m.type!='SUBSURF':continue
  if o.name in ('Relaxed zip hoodie','Teeth','Tongue'):
   o.modifiers.remove(m);continue
  bpy.context.view_layer.objects.active=o;bpy.ops.object.select_all(action='DESELECT');o.select_set(True);m.levels=1;bpy.ops.object.modifier_apply(modifier=m.name)
 # Normalize only actual rig bone weights; largest 4 matches Unity importer.
 groups={g.index:g for g in o.vertex_groups};unweighted=0
 for vert in o.data.vertices:
  ws=[(groups[g.group],g.weight) for g in vert.groups if g.group in groups and groups[g.group].name in bones and g.weight>1e-6];ws.sort(key=lambda x:-x[1]);top=ws[:4];total=sum(w for _,w in top)
  if not total:unweighted+=1;continue
  for g,w in ws[4:]:g.remove([vert.index])
  for g,w in top:g.add([vert.index],w/total,'REPLACE')
 assert not unweighted,(o.name,unweighted)
 for p in o.data.polygons:p.use_smooth=True
# Root ground offset preserves all bone local matrices. Reimport audit records
# actual grounded sole after baked shoe smoothing.
shoe=bpy.data.objects['Ivory sneakers'];mn=min(p.co.z for p in shoe.data.vertices);rig.location.z=-mn;bpy.context.view_layer.update();assert bones=={b.name:{'head':list(b.head_local),'tail':list(b.tail_local),'matrix':[list(r) for r in b.matrix_local],'parent':b.parent.name if b.parent else None} for b in rig.data.bones}
# Stable URP material identifiers and preserved exact packed source textures.
mat_dir=stage/'Assets'/'_Game'/'Art'/'Materials'/'SonyaMakeHuman';tex_dir=mat_dir/'Textures';tex_dir.mkdir(parents=True,exist_ok=True);fbx_dir=stage/'Assets'/'_Game'/'Resources'/'FamilyAlbumCut'/'Portrait';fbx_dir.mkdir(parents=True,exist_ok=True)
mat_names={'Anatomical head, neck and hands':['Skin'],'Irises and sclera':['Eyes'],'Eyebrows':['Brows'],'Eyelashes':['Lashes'],'Teeth':['Teeth'],'Tongue':['Tongue'],'Sonya soft layered hair':['Hair'],'Casual denim and tee':['Denim','Tee'],'Ivory sneakers':['Sneakers'],'Relaxed zip hoodie':['Hoodie']}
mat_manifest=[]
for on,ns in mat_names.items():
 o=bpy.data.objects[on];assert len(o.data.materials)==len(ns)
 for mat,base in zip(o.data.materials,ns):
  mat.name='SonyaMH_'+base;bs=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED');info={'name':mat.name,'base':base,'color':list(bs.inputs['Base Color'].default_value) if not bs.inputs['Base Color'].is_linked else [1,1,1,1],'roughness':float(bs.inputs['Roughness'].default_value),'alpha_clip':base in ('Hair','Lashes','Brows'),'textures':{}}
  for n in mat.node_tree.nodes:
   if n.type!='TEX_IMAGE' or not n.image:continue
   if n.name not in ('DiffuseTexture','NormalMapTextue'):continue
   kind='base' if n.name=='DiffuseTexture' else 'normal';img=n.image;fname=base+('_Normal.png' if kind=='normal' else '_Base.png');dst=tex_dir/fname
   if img.packed_file:dst.write_bytes(img.packed_file.data)
   else:dst.write_bytes(Path(bpy.path.abspath(img.filepath)).read_bytes())
   # Header must really be PNG; original CC0 maps and re-colored hoodie all PNG.
   assert dst.read_bytes()[:8]==b'\x89PNG\r\n\x1a\n',dst
   info['textures'][kind]=fname;img.filepath=str(dst)
  if 'normal' in info['textures']:info['normal_strength']=float(next(n for n in mat.node_tree.nodes if n.type=='NORMAL_MAP').inputs['Strength'].default_value)
  mat_manifest.append(info)
mesh_stats={}
for o in [x for x in sc.objects if x.type=='MESH']:
 o.data.calc_loop_triangles();mesh_stats[o.name]={'verts':len(o.data.vertices),'tris':len(o.data.loop_triangles),'material_names':[m.name for m in o.data.materials],'skin_bones':sorted({o.vertex_groups[g.group].name for p in o.data.vertices for g in p.groups if g.weight>1e-5 and o.vertex_groups[g.group].name in bones}),'shapes':{k.name:max((p.co-b.co).length for p,b in zip(k.data,o.data.shape_keys.key_blocks[0].data)) for k in o.data.shape_keys.key_blocks if k.name!='Basis'} if o.data.shape_keys else {}}
# Export exact same axis/unit settings as existing SonyaPortrait build script.
bpy.ops.object.select_all(action='SELECT');bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(fbx_dir/'SonyaPortrait.fbx'),object_types={'ARMATURE','MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',add_leaf_bones=False,bake_anim=False,use_mesh_modifiers=False,axis_forward='-Z',axis_up='Y',path_mode='STRIP')
(v/'Source'/'export_manifest.json').write_text(json.dumps({'bones':bones,'ground_offset':float(rig.location.z),'mesh':mesh_stats,'materials':mat_manifest,'total_tris':sum(m['tris'] for m in mesh_stats.values())},indent=2));bpy.ops.file.pack_all();bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(v/'Source'/'Sonya_MakeHuman_V5b_Export.blend'),compress=True);print('DONE',len(bones),sum(m['tris'] for m in mesh_stats.values()),rig.location.z,mesh_stats[body.name])
