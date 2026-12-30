import bpy,sys,math,json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
v=Path(sys.argv[sys.argv.index('--')+1]);bpy.ops.wm.open_mainfile(filepath=str(v/'Source'/'Sonya_MakeHuman_V5b.blend'));rig=bpy.data.objects['Sonya_Rig'];body=bpy.data.objects['Anatomical head, neck and hands'];pants=bpy.data.objects['Casual denim and tee'];shoe=bpy.data.objects['Ivory sneakers'];
for ac in ['Sonya_RelaxedNeutral','Sonya_RelaxedHandsOpen']:
 rig.animation_data.action=bpy.data.actions[ac];bpy.context.scene.frame_set(1);bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get();b=body.evaluated_get(deps);p=pants.evaluated_get(deps);s=shoe.evaluated_get(deps);vs=[p.matrix_world@x.co for x in p.data.vertices];faces=[list(f.vertices) for f in p.data.polygons];tree=BVHTree.FromPolygons(vs,faces,all_triangles=False);names=[g.name for g in b.vertex_groups]
 print('ACTION',ac)
 for side,sgn in [('Left',1),('Right',-1)]:
  pred=[];hand=[]
  for vert in b.data.vertices:
   pt=b.matrix_world@vert.co
   if not any(names[g.group].startswith(side+'Hand') and g.weight>.5 for g in vert.groups if g.group<len(names)):continue
   if pt.z>rig.pose.bones[side+'Hand'].head.z-.006:continue
   hand.append(pt);hit,n,i,d=tree.ray_cast(Vector((sgn*.6,pt.y,pt.z)),Vector((-sgn,0,0)),.6)
   if hit is not None:pred.append((pt.x-hit.x)*sgn)
  print(side,'hand sample',len(hand),'at pants',len(pred),'clearance min',min(pred) if pred else None,'penetrating',sum(q<-.002 for q in pred),'wrist',list(rig.pose.bones[side+'Hand'].head),'ankle',list(rig.pose.bones[side+'Foot'].head));print('sole minimum',min((s.matrix_world@x.co).z for x in s.data.vertices if (s.matrix_world@x.co).x*sgn>0))
