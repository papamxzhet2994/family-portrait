import bpy,sys,json,math
from pathlib import Path
from mathutils import Vector
v=Path(sys.argv[sys.argv.index('--')+1]);manifest=json.loads((v/'Source'/'export_manifest.json').read_text());fbx=v/'Integration'/'Assets'/'_Game'/'Resources'/'FamilyAlbumCut'/'Portrait'/'SonyaPortrait.fbx';bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(fbx),automatic_bone_orientation=False,use_custom_normals=True);bones=[o for o in bpy.context.scene.objects if o.type=='ARMATURE'];assert len(bones)==1;rig=bones[0];b=bones[0].data.bones;assert set(x.name for x in b)==set(manifest['bones']);error=0
for bn in b:
 d=manifest['bones'][bn.name];assert (bn.parent.name if bn.parent else None)==d['parent'];actual=rig.matrix_world@bn.head_local;expected=Vector(d['head'])+Vector((0,0,manifest['ground_offset']));error=max(error,(actual-expected).length)
assert error<.002,error
stats={};total=0
for o in bpy.context.scene.objects:
 if o.type!='MESH':continue
 assert o.name in manifest['mesh'],o.name;expected=manifest['mesh'][o.name];o.data.calc_loop_triangles();tris=len(o.data.loop_triangles);total+=tris
 assert tris==expected['tris'],(o.name,tris,expected['tris']);assert len(o.data.uv_layers)>0;assert list(m.name for m in o.data.materials)==expected['material_names'];assert any(m.type=='ARMATURE' and m.object==rig for m in o.modifiers);groups={g.index:g.name for g in o.vertex_groups};bad=[];maxw=0
 for vert in o.data.vertices:
  ws=[g.weight for g in vert.groups if groups[g.group] in manifest['bones'] and g.weight>1e-6];maxw=max(maxw,len(ws))
  if abs(sum(ws)-1)>.0001 or len(ws)>4:bad.append(vert.index)
 assert not bad,(o.name,len(bad));keys={k.name:max((p.co-b.co).length for p,b in zip(k.data,o.data.shape_keys.key_blocks[0].data)) for k in o.data.shape_keys.key_blocks if k.name!='Basis'} if o.data.shape_keys else {};assert set(keys)==set(expected['shapes']),keys
 for name,d in keys.items():assert abs(d-expected['shapes'][name])<.001,(o.name,name,d,expected['shapes'][name])
 pts=[o.matrix_world@p.co for p in o.data.vertices];bounds=[[min(p[i] for p in pts) for i in range(3)],[max(p[i] for p in pts) for i in range(3)]];stats[o.name]={'vertices':len(o.data.vertices),'triangles':tris,'max_influences':maxw,'shapes':keys,'world_bounds':bounds,'materials':expected['material_names']}
assert len(stats)==len(manifest['mesh']);assert abs(stats['Ivory sneakers']['world_bounds'][0][2])<.002;assert stats['Anatomical head, neck and hands']['world_bounds'][0][2]>.85
out={'bone_count':len(b),'max_world_joint_error_m':error,'rig_matrix_world':[list(r) for r in rig.matrix_world],'total_tris':total,'meshes':stats};(v/'Source'/'reimport_audit.json').write_text(json.dumps(out,indent=2));print('PASS',out)
